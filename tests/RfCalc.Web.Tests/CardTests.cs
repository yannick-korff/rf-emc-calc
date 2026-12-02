using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using RfCalc.Web;

namespace RfCalc.Web.Tests;

/// <summary>
/// Renders every card of the catalog, so a new card is tested without writing a new test.
/// </summary>
public class CardTests : BunitContext
{
    public CardTests()
    {
        // The cards only call the clipboard, which needs no answer in a test.
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<CardNavigator>();
    }

    public static TheoryData<string> CardIds()
    {
        var ids = new TheoryData<string>();

        foreach (CardEntry entry in CardCatalog.All)
        {
            ids.Add(entry.Id);
        }

        return ids;
    }

    /// <summary>
    /// Values that a hand-edited link could contain. None of them may break a card.
    /// </summary>
    private static readonly string[] HostileValues =
    [
        "", "abc", "-1", "0", "1e308", "1e-320", "1e400", "NaN", "Infinity", "∞", "dBµV", "BandPass", "999",
    ];

    [Theory]
    [MemberData(nameof(CardIds))]
    public void ACardHasNoHeadingOfItsOwn(string cardId)
    {
        // The page draws the heading from the catalog, so a second one in the card would show twice.
        CardEntry entry = CardCatalog.All.Single(card => card.Id == cardId);

        IRenderedComponent<DynamicComponent> card = RenderCard(entry);

        Assert.Empty(card.FindAll("h2"));
    }

    [Theory]
    [MemberData(nameof(CardIds))]
    public void EveryCardCanBeShared(string cardId)
    {
        CardEntry entry = CardCatalog.All.Single(card => card.Id == cardId);

        Assert.True(entry.ComponentType.IsAssignableTo(typeof(IShareableCard)), $"{cardId} has no share link.");
    }

    /// <summary>
    /// Every number in the link is doubled and loaded into a new card. Saving that card must give
    /// exactly the changed values back. This finds an input that is saved under one name and loaded
    /// under another, or not loaded at all.
    /// </summary>
    [Theory]
    [MemberData(nameof(CardIds))]
    public void ChangedInputsComeBackFromTheLink(string cardId)
    {
        CardEntry entry = CardCatalog.All.Single(card => card.Id == cardId);
        Dictionary<string, string> saved = ReadPairs(SaveInputs(RenderCard(entry)));

        var changed = new ShareValues();

        foreach ((string name, string value) in saved)
        {
            changed[name] = double.TryParse(value, System.Globalization.CultureInfo.InvariantCulture, out double number)
                ? (number * 2).ToString(System.Globalization.CultureInfo.InvariantCulture)
                : value;
        }

        IRenderedComponent<DynamicComponent> secondCard = RenderCard(entry);
        LoadInputs(secondCard, changed);

        Assert.Equal(ReadPairs(changed.ToText()), ReadPairs(SaveInputs(secondCard)));
    }

    /// <summary>
    /// Each input of a card gets each hostile value, one after the other. The card must neither throw
    /// nor fail to render, it may only show an error message.
    /// </summary>
    [Theory]
    [MemberData(nameof(CardIds))]
    public void HostileValuesInALinkDoNotBreakTheCard(string cardId)
    {
        CardEntry entry = CardCatalog.All.Single(card => card.Id == cardId);
        IEnumerable<string> names = ReadPairs(SaveInputs(RenderCard(entry))).Keys;

        foreach (string name in names)
        {
            foreach (string hostileValue in HostileValues)
            {
                IRenderedComponent<DynamicComponent> card = RenderCard(entry);

                Exception? exception = Record.Exception(() => LoadInputs(card, new ShareValues { [name] = hostileValue }));

                Assert.True(exception is null, $"{cardId}: {name}={hostileValue} throws {exception?.GetType().Name}: {exception?.Message}");
                Assert.NotEmpty(card.Markup);
            }
        }
    }

    [Theory]
    [InlineData("field-strength", "powerUnit=dB%C2%B5V")]
    [InlineData("receiver", "readingUnit=dB%C2%B5A")]
    [InlineData("rc-filter", "type=BandPass")]
    [InlineData("wavelength", "frequency=1e300&frequencyUnit=GHz")]
    [InlineData("coax", "innerDiameter=1e-310")]
    [InlineData("rise-time", "direction=BandwidthToRiseTime&bandwidth=1e-310&bandwidthUnit=Hz")]
    [InlineData("db-sum", "operation=SubtractNoise&first=1e-17&second=0")]
    public void TheLinksFromTheReviewNoLongerBreakTheCard(string cardId, string inputs)
    {
        CardEntry entry = CardCatalog.All.Single(card => card.Id == cardId);
        IRenderedComponent<DynamicComponent> card = RenderCard(entry);

        LoadInputs(card, ShareValues.Parse(inputs));

        Assert.NotEmpty(card.Markup);
    }

    // ---------- Helpers ----------

    private IRenderedComponent<DynamicComponent> RenderCard(CardEntry entry)
    {
        return Render<DynamicComponent>(parameters => parameters.Add(component => component.Type, entry.ComponentType));
    }

    private static IShareableCard Shareable(IRenderedComponent<DynamicComponent> card)
    {
        return (IShareableCard)card.Instance.Instance!;
    }

    private static string SaveInputs(IRenderedComponent<DynamicComponent> card)
    {
        return Shareable(card).SaveInputs().ToText();
    }

    /// <summary>
    /// The card calls StateHasChanged, so the inputs are set on the dispatcher of the renderer, like in the app.
    /// </summary>
    private static void LoadInputs(IRenderedComponent<DynamicComponent> card, ShareValues values)
    {
        card.InvokeAsync(() => Shareable(card).LoadInputs(values)).GetAwaiter().GetResult();
    }

    private static Dictionary<string, string> ReadPairs(string text)
    {
        return text.Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Select(pair => pair.Split('=', 2))
            .ToDictionary(parts => Uri.UnescapeDataString(parts[0]), parts => Uri.UnescapeDataString(parts[1]));
    }
}
