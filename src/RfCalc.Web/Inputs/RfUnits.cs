namespace RfCalc.Web.Inputs;

/// <summary>
/// The unit lists of this calculator, so every card offers the same units for the same quantity.
/// </summary>
/// <remarks>
/// The symbols are part of shared links (…&amp;frequencyUnit=kHz), so a symbol must not be removed from a list.
/// </remarks>
public static class RfUnits
{
    public static readonly UnitOption[] Frequency =
    [
        new UnitOption("Hz", 1), new UnitOption("kHz", 1e3), new UnitOption("MHz", 1e6), new UnitOption("GHz", 1e9),
    ];

    public static readonly UnitOption[] Length =
    [
        new UnitOption("mm", 1e-3), new UnitOption("cm", 1e-2), new UnitOption("m", 1), new UnitOption("km", 1e3),
    ];

    public static readonly UnitOption[] Time =
    [
        new UnitOption("ps", 1e-12), new UnitOption("ns", 1e-9), new UnitOption("µs", 1e-6), new UnitOption("ms", 1e-3),
    ];

    public static readonly UnitOption[] Resistance =
    [
        new UnitOption("Ω", 1), new UnitOption("kΩ", 1e3), new UnitOption("MΩ", 1e6),
    ];

    public static readonly UnitOption[] Inductance =
    [
        new UnitOption("pH", 1e-12), new UnitOption("nH", 1e-9), new UnitOption("µH", 1e-6), new UnitOption("mH", 1e-3),
    ];

    public static readonly UnitOption[] Capacitance =
    [
        new UnitOption("pF", 1e-12), new UnitOption("nF", 1e-9), new UnitOption("µF", 1e-6),
    ];
}
