namespace RfCalc.Core;

/// <summary>
/// A unit for voltage, power or current levels, for example "mV", "dBm" or "dBµA".
/// </summary>
/// <remarks>
/// The constructor is private, so only the units defined below exist.
/// Every unit is therefore a single instance and can be compared with ==.
/// </remarks>
public sealed class LevelUnit
{
    public static readonly LevelUnit Volt = new("V", Quantity.Voltage, Scale.Linear, 1);
    public static readonly LevelUnit Millivolt = new("mV", Quantity.Voltage, Scale.Linear, 1e-3);
    public static readonly LevelUnit Microvolt = new("µV", Quantity.Voltage, Scale.Linear, 1e-6);
    public static readonly LevelUnit DecibelVolt = new("dBV", Quantity.Voltage, Scale.Logarithmic, 1);
    public static readonly LevelUnit DecibelMillivolt = new("dBmV", Quantity.Voltage, Scale.Logarithmic, 1e-3);
    public static readonly LevelUnit DecibelMicrovolt = new("dBµV", Quantity.Voltage, Scale.Logarithmic, 1e-6);

    public static readonly LevelUnit Watt = new("W", Quantity.Power, Scale.Linear, 1);
    public static readonly LevelUnit Milliwatt = new("mW", Quantity.Power, Scale.Linear, 1e-3);
    public static readonly LevelUnit Microwatt = new("µW", Quantity.Power, Scale.Linear, 1e-6);
    public static readonly LevelUnit DecibelWatt = new("dBW", Quantity.Power, Scale.Logarithmic, 1);
    public static readonly LevelUnit DecibelMilliwatt = new("dBm", Quantity.Power, Scale.Logarithmic, 1e-3);

    /// <summary>
    /// The disturbance power of CISPR 14-1, measured with the absorbing clamp.
    /// </summary>
    public static readonly LevelUnit DecibelPicowatt = new("dBpW", Quantity.Power, Scale.Logarithmic, 1e-12);

    public static readonly LevelUnit Ampere = new("A", Quantity.Current, Scale.Linear, 1);
    public static readonly LevelUnit Milliampere = new("mA", Quantity.Current, Scale.Linear, 1e-3);
    public static readonly LevelUnit Microampere = new("µA", Quantity.Current, Scale.Linear, 1e-6);
    public static readonly LevelUnit DecibelAmpere = new("dBA", Quantity.Current, Scale.Logarithmic, 1);
    public static readonly LevelUnit DecibelMicroampere = new("dBµA", Quantity.Current, Scale.Logarithmic, 1e-6);

    /// <summary>
    /// All units in the order in which they are shown in the user interface.
    /// </summary>
    public static IReadOnlyList<LevelUnit> All { get; } =
    [
        Volt, Millivolt, Microvolt, DecibelVolt, DecibelMillivolt, DecibelMicrovolt,
        Watt, Milliwatt, Microwatt, DecibelWatt, DecibelMilliwatt, DecibelPicowatt,
        Ampere, Milliampere, Microampere, DecibelAmpere, DecibelMicroampere,
    ];

    private LevelUnit(string symbol, Quantity quantity, Scale scale, double referenceValue)
    {
        Symbol = symbol;
        Quantity = quantity;
        Scale = scale;
        ReferenceValue = referenceValue;
    }

    /// <summary>
    /// The symbol that is shown to the user, for example "dBµV".
    /// </summary>
    public string Symbol { get; }

    /// <summary>
    /// Whether the unit describes a voltage, a power or a current.
    /// </summary>
    public Quantity Quantity { get; }

    /// <summary>
    /// Whether the unit is linear or logarithmic.
    /// </summary>
    public Scale Scale { get; }

    /// <summary>
    /// For linear units, the size of one unit in volts, watts or amperes (0.001 for mV).
    /// For logarithmic units, the level that corresponds to 0 dB (1 µV for dBµV).
    /// </summary>
    public double ReferenceValue { get; }

    public static LevelUnit FromSymbol(string symbol)
    {
        foreach (LevelUnit unit in All)
        {
            if (unit.Symbol == symbol)
            {
                return unit;
            }
        }

        throw new ArgumentException($"Unknown level unit \"{symbol}\".", nameof(symbol));
    }

    public override string ToString()
    {
        return Symbol;
    }
}
