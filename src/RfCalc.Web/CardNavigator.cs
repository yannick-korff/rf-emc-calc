using System.Text.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace RfCalc.Web;

/// <summary>
/// The navigation between the cards: which card is in view, which cards are pinned,
/// jumping to a card and copying links. The page, the path in the bar and the keyboard
/// shortcuts all use this one object, so they always agree.
/// </summary>
/// <remarks>
/// The browser parts are direct calls into the browser: localStorage for the pins, the clipboard
/// and the address without a new history entry. js/navigation.js does the scrolling, and through
/// NavigationShell it reports the card in view and the pressed keys.
/// </remarks>
public sealed class CardNavigator(IJSRuntime js, NavigationManager navigation)
{
    /// <summary>
    /// In a shared link, the inputs follow the card ID after a "?": …/#lc-filter?type=BandPass&amp;order=3.
    /// </summary>
    public const char InputsSeparator = '?';

    private const string PinsStorageKey = "rf-emc-calc.pinned";

    private readonly HashSet<string> pinnedIds = [];

    /// <summary>
    /// Raised when another card comes into view, so the path in the bar is drawn again.
    /// </summary>
    public event Action? CurrentCardChanged;

    /// <summary>
    /// The card at the top of the view, or null at the very top of the page.
    /// </summary>
    public CardEntry? CurrentCard { get; private set; }

    /// <summary>
    /// Pinned cards first, then all others, both in the order of the catalog. This is the order of the page.
    /// </summary>
    public IEnumerable<CardEntry> OrderedEntries =>
        CardCatalog.All.Where(entry => IsPinned(entry.Id))
            .Concat(CardCatalog.All.Where(entry => !IsPinned(entry.Id)));

    public bool IsPinned(string cardId) => pinnedIds.Contains(cardId);

    // ---------- Card in view ----------

    /// <summary>
    /// Called by js/navigation.js while scrolling, with the ID of the card at the top of the view.
    /// </summary>
    public void ShowCardInView(string? cardId)
    {
        CardEntry? card = CardCatalog.All.FirstOrDefault(entry => entry.Id == cardId);

        if (card == CurrentCard)
        {
            return;
        }

        CurrentCard = card;
        CurrentCardChanged?.Invoke();
    }

    // ---------- Jumping ----------

    /// <summary>
    /// Counts the jumps, so a delayed jump can see whether the user jumped somewhere else in the meantime.
    /// </summary>
    public int JumpCount { get; private set; }

    /// <summary>
    /// Scrolls to a card and puts it into the address. When a shared link is opened, the address
    /// is kept, so a reload still has the inputs.
    /// </summary>
    public async Task JumpToAsync(string cardId, bool keepAddress = false)
    {
        if (!CardCatalog.All.Any(entry => entry.Id == cardId))
        {
            return;
        }

        JumpCount++;

        // The path shows the target at once, not the cards that pass by while scrolling.
        // The scrolling starts before the address is set, so no report of another card comes in between.
        ShowCardInView(cardId);
        await js.InvokeVoidAsync("rfNavigation.scrollToCard", cardId);

        if (!keepAddress)
        {
            await SetAddressAsync(cardId);
        }
    }

    /// <summary>
    /// Jumps to the first card of a group. A pinned card of that group is skipped,
    /// because it sits at the top of the page and not in its group.
    /// </summary>
    public async Task JumpToGroupAsync(string group)
    {
        List<CardEntry> inGroup = OrderedEntries.Where(entry => entry.Group == group).ToList();
        CardEntry? target = inGroup.FirstOrDefault(entry => !IsPinned(entry.Id)) ?? inGroup.FirstOrDefault();

        if (target is not null)
        {
            await JumpToAsync(target.Id);
        }
    }

    /// <summary>
    /// Jumps to the next card (step 1) or the previous card (step -1) in the order of the page.
    /// At the very top of the page, the next card is the first one, and there is no previous one.
    /// </summary>
    public async Task JumpByAsync(int step)
    {
        if (CurrentCard is null && step < 0)
        {
            return;
        }

        List<CardEntry> entries = OrderedEntries.ToList();
        int index = CurrentCard is null ? -1 : entries.IndexOf(CurrentCard);
        int nextIndex = Math.Clamp(index + step, 0, entries.Count - 1);

        await JumpToAsync(entries[nextIndex].Id);
    }

    // ---------- Address and links ----------

    /// <summary>
    /// Reads the card and the shared inputs from an address, for example
    /// …/#lc-filter?type=BandPass gives ("lc-filter", "type=BandPass").
    /// </summary>
    /// <remarks>
    /// The address comes from the caller: NavigationManager.Uri is only up to date at the start and after
    /// a navigation, because the address set by <see cref="SetAddressAsync"/> does not reach it.
    /// </remarks>
    public static (string? CardId, string? Inputs) ReadAddress(string address)
    {
        int hashIndex = address.IndexOf('#');

        if (hashIndex < 0)
        {
            return (null, null);
        }

        string[] parts = address[(hashIndex + 1)..].Split(InputsSeparator, 2);
        string cardId = Uri.UnescapeDataString(parts[0]);
        string? inputs = parts.Length == 2 ? parts[1] : null;

        return (cardId, inputs);
    }

    /// <summary>
    /// Copies a link like …/#lc-filter or …/#lc-filter?type=BandPass and puts it into the address.
    /// If the clipboard is not available, for example on pages without HTTPS, the link can still be
    /// taken from the address bar.
    /// </summary>
    public async Task<bool> CopyLinkAsync(string hash)
    {
        // The clipboard comes first: Safari only allows it directly after the click.
        bool isCopied;

        try
        {
            await js.InvokeVoidAsync("navigator.clipboard.writeText", navigation.BaseUri + "#" + hash);
            isCopied = true;
        }
        catch (JSException)
        {
            isCopied = false;
        }

        await SetAddressAsync(hash);
        return isCopied;
    }

    /// <summary>
    /// Puts a card into the address without a new entry in the browser history. This only happens
    /// on a real action, so the address always names exactly that card, even when several cards
    /// stand side by side.
    /// </summary>
    /// <remarks>
    /// Browsers limit how often the address may change, Safari to about 100 times in 30 seconds.
    /// Above that, the address simply stays as it is, and the jump still works.
    /// </remarks>
    private async Task SetAddressAsync(string hash)
    {
        try
        {
            await js.InvokeVoidAsync("history.replaceState", null, "", "#" + hash);
        }
        catch (JSException)
        {
            // The address is only a convenience, so a refused change is not an error.
        }
    }

    // ---------- Pins ----------

    /// <summary>
    /// The pinned cards are saved in the browser only. If storage is blocked, for example in a
    /// private window, pinning still works until the page is closed.
    /// </summary>
    public async Task LoadPinsAsync()
    {
        string? saved;

        try
        {
            saved = await js.InvokeAsync<string?>("localStorage.getItem", PinsStorageKey);
        }
        catch (JSException)
        {
            return;
        }

        string[] savedIds = ParseSavedIds(saved);
        pinnedIds.Clear();
        pinnedIds.UnionWith(savedIds.Where(id => CardCatalog.All.Any(entry => entry.Id == id)));
    }

    public async Task TogglePinAsync(string cardId)
    {
        if (!pinnedIds.Remove(cardId))
        {
            pinnedIds.Add(cardId);
        }

        try
        {
            await js.InvokeVoidAsync("localStorage.setItem", PinsStorageKey, JsonSerializer.Serialize(pinnedIds.ToArray()));
        }
        catch (JSException)
        {
            // Storage is blocked, so the pins are only kept until the page is closed.
        }
    }

    /// <summary>
    /// The pins are saved as a JSON array of card IDs. Anything else, for example an edited entry, counts as no pins.
    /// </summary>
    private static string[] ParseSavedIds(string? saved)
    {
        if (string.IsNullOrEmpty(saved))
        {
            return [];
        }

        try
        {
            return JsonSerializer.Deserialize<string[]>(saved) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }
}
