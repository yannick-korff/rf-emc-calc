namespace RfCalc.Web.Navigation;

/// <summary>
/// The format of a link to a card, in one place: …/#lc-filter for the card alone, and
/// …/#lc-filter?type=BandPass&amp;order=3 for a card with its inputs.
/// </summary>
/// <remarks>
/// Everything after the # stays in the browser and never reaches the server. So the "?" can be used
/// inside it, and GitHub Pages serves the page for every such link.
/// </remarks>
public static class CardLink
{
    /// <summary>
    /// Separates the card ID from its inputs.
    /// </summary>
    public const char InputsSeparator = '?';

    /// <summary>
    /// The part after the #, for example "lc-filter" or "lc-filter?type=BandPass".
    /// </summary>
    public static string Hash(string cardId, ShareValues? inputs = null)
    {
        return inputs is null ? cardId : cardId + InputsSeparator + inputs.ToText();
    }

    /// <summary>
    /// Reads the card and its inputs from an address, for example
    /// …/#lc-filter?type=BandPass gives ("lc-filter", "type=BandPass").
    /// Without a #, both are null. Without inputs, only the inputs are null.
    /// </summary>
    public static (string? CardId, string? Inputs) Read(string address)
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
}
