using RfCalc.Web.Cards;

namespace RfCalc.Web.Navigation;

/// <summary>
/// One calculator card: its address on the page, its title, its group and its component.
/// </summary>
/// <remarks>
/// The ID is the anchor in the URL, for example "lc-filter" in …/rf-emc-calc/#lc-filter,
/// so it should not change once the page is online, or saved links would break.
/// The title is the heading of the card on the page, and the search finds cards by it.
/// </remarks>
public sealed class CardEntry
{
    public CardEntry(string id, string title, string group, Type componentType, bool isWide = false)
    {
        Id = id;
        Title = title;
        Group = group;
        ComponentType = componentType;
        IsWide = isWide;
    }

    public string Id { get; }

    public string Title { get; }

    public string Group { get; }

    public Type ComponentType { get; }

    /// <summary>
    /// A tall card takes two columns of the page, and its content flows in two columns inside,
    /// so it gets about half as high. Only with at least two columns, on a phone it has the full width anyway.
    /// </summary>
    public bool IsWide { get; }
}

/// <summary>
/// All cards in the order of the page, grouped by topic. The page, the search, the path in the
/// header, the keyboard shortcuts and the phone menu all use this list, so a new card is only
/// added here.
/// </summary>
public static class CardCatalog
{
    /// <summary>
    /// The groups in the order of the page. The keys 1 to 7 jump to them.
    /// </summary>
    public static IReadOnlyList<string> Groups { get; } =
    [
        "levels", "lines", "filters", "matching", "fields", "emission", "immunity",
    ];

    public static IReadOnlyList<CardEntry> All { get; } =
    [
        new("level-converter", "Level converter", "levels", typeof(LevelConverterCard), isWide: true),
        new("field-units", "Field strength units", "levels", typeof(FieldUnitsCard)),
        new("db-ratio", "dB ↔ ratio", "levels", typeof(DecibelRatioCard)),
        new("db-sum", "dB level sum", "levels", typeof(LevelSumCard)),

        new("wavelength", "Wavelength and frequency", "lines", typeof(WavelengthCard)),
        new("coax", "Coax impedance", "lines", typeof(CoaxImpedanceCard)),
        new("reactance", "Reactance and resonance", "lines", typeof(ReactanceCard)),
        new("decoupling", "Decoupling capacitors", "lines", typeof(DecouplingCard)),
        new("rise-time", "Rise time ↔ bandwidth", "lines", typeof(RiseTimeCard)),

        new("rc-filter", "RC filter", "filters", typeof(RcFilterCard)),
        new("lc-filter", "LC filter design", "filters", typeof(LcFilterCard), isWide: true),
        new("emi-filter", "EMI line filter", "filters", typeof(EmiFilterCard), isWide: true),

        new("vswr", "VSWR ↔ return loss", "matching", typeof(MismatchCard)),
        new("l-matching", "L matching network", "matching", typeof(LMatchingCard), isWide: true),
        new("attenuator", "Attenuator pad", "matching", typeof(AttenuatorPadCard)),

        new("field-strength", "Field strength and transmit power", "fields", typeof(FieldStrengthCard)),
        new("near-far-field", "Near field and far field", "fields", typeof(FarFieldCard)),
        new("path-loss", "Free-space path loss", "fields", typeof(PathLossCard)),
        new("antenna-factor", "Antenna factor ↔ gain", "fields", typeof(AntennaFactorCard)),

        new("receiver", "Receiver reading → field strength", "emission", typeof(ReceiverCard)),
        new("noise-floor", "Receiver noise floor", "emission", typeof(NoiseFloorCard)),
        new("trapezoid", "Trapezoid spectrum", "emission", typeof(TrapezoidCard), isWide: true),

        new("radiated-immunity", "Radiated immunity power", "immunity", typeof(RadiatedImmunityCard)),
        new("conducted-immunity", "Conducted immunity power", "immunity", typeof(ConductedImmunityCard)),
    ];

    /// <summary>
    /// The cards whose title, ID or group contain every word of the query, ignoring case.
    /// "lc fil" finds "LC filter design", "imm" finds both immunity cards.
    /// </summary>
    public static IReadOnlyList<CardEntry> Search(string query)
    {
        string[] words = query.Split(' ', StringSplitOptions.RemoveEmptyEntries);

        return All
            .Where(entry => words.All(word =>
                $"{entry.Title} {entry.Id} {entry.Group}".Contains(word, StringComparison.OrdinalIgnoreCase)))
            .ToList();
    }
}
