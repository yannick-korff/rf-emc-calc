namespace RfCalc.Web.Inputs;

/// <summary>
/// A unit in a select box together with its factor to the SI unit, for example "MHz" with 1e6.
/// </summary>
/// <remarks>
/// The lists are collected here, so every card offers the same units for the same quantity.
/// A value is converted into the SI unit with <see cref="ToSi"/>, for example 100 MHz into 1e8 Hz.
/// </remarks>
public sealed class UnitOption
{
    private UnitOption(string symbol, double factor)
    {
        Symbol = symbol;
        Factor = factor;
    }

    public string Symbol { get; }

    public double Factor { get; }

    public static readonly UnitOption[] Frequency =
    [
        new("Hz", 1), new("kHz", 1e3), new("MHz", 1e6), new("GHz", 1e9),
    ];

    public static readonly UnitOption[] Length =
    [
        new("mm", 1e-3), new("cm", 1e-2), new("m", 1), new("km", 1e3),
    ];

    public static readonly UnitOption[] Time =
    [
        new("ps", 1e-12), new("ns", 1e-9), new("µs", 1e-6), new("ms", 1e-3),
    ];

    public static readonly UnitOption[] Resistance =
    [
        new("Ω", 1), new("kΩ", 1e3), new("MΩ", 1e6),
    ];

    public static readonly UnitOption[] Inductance =
    [
        new("pH", 1e-12), new("nH", 1e-9), new("µH", 1e-6), new("mH", 1e-3),
    ];

    public static readonly UnitOption[] Capacitance =
    [
        new("pF", 1e-12), new("nF", 1e-9), new("µF", 1e-6),
    ];

    /// <summary>
    /// Converts a value in the unit with the given symbol into the SI unit of the list.
    /// </summary>
    public static double ToSi(double value, string symbol, UnitOption[] units)
    {
        foreach (UnitOption unit in units)
        {
            if (unit.Symbol == symbol)
            {
                return value * unit.Factor;
            }
        }

        throw new ArgumentException($"Unknown unit \"{symbol}\".", nameof(symbol));
    }
}
