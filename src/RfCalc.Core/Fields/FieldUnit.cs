namespace RfCalc.Core;

/// <summary>
/// The quantity that a field unit describes.
/// </summary>
public enum FieldQuantity
{
    Electric,
    Magnetic,
    PowerDensity,
}

/// <summary>
/// A unit of the electric field, the magnetic field or the power density, for example "dBµV/m" or "mW/cm²".
/// </summary>
/// <remarks>
/// Like <see cref="LevelUnit"/>, the constructor is private, so every unit is a single instance.
/// The base units are V/m, A/m and W/m².
/// </remarks>
public sealed class FieldUnit
{
    /// <summary>
    /// The magnetic constant μ₀ in H/m, which links the flux density B = μ₀ · H to the field strength.
    /// Since 2019 it is a measured value, which differs from 4π · 10⁻⁷ by less than 10⁻⁹.
    /// </summary>
    public const double MagneticConstant = 4 * Math.PI * 1e-7;

    public static readonly FieldUnit VoltPerMeter = new("V/m", FieldQuantity.Electric, Scale.Linear, 1);
    public static readonly FieldUnit MillivoltPerMeter = new("mV/m", FieldQuantity.Electric, Scale.Linear, 1e-3);
    public static readonly FieldUnit MicrovoltPerMeter = new("µV/m", FieldQuantity.Electric, Scale.Linear, 1e-6);
    public static readonly FieldUnit DecibelMicrovoltPerMeter = new("dBµV/m", FieldQuantity.Electric, Scale.Logarithmic, 1e-6);

    public static readonly FieldUnit AmperePerMeter = new("A/m", FieldQuantity.Magnetic, Scale.Linear, 1);
    public static readonly FieldUnit MilliamperePerMeter = new("mA/m", FieldQuantity.Magnetic, Scale.Linear, 1e-3);
    public static readonly FieldUnit MicroamperePerMeter = new("µA/m", FieldQuantity.Magnetic, Scale.Linear, 1e-6);
    public static readonly FieldUnit DecibelMicroamperePerMeter = new("dBµA/m", FieldQuantity.Magnetic, Scale.Logarithmic, 1e-6);

    // The flux density in tesla, converted to the field strength H = B / μ₀ in A/m.
    public static readonly FieldUnit Microtesla = new("µT", FieldQuantity.Magnetic, Scale.Linear, 1e-6 / MagneticConstant);
    public static readonly FieldUnit DecibelPicotesla = new("dBpT", FieldQuantity.Magnetic, Scale.Logarithmic, 1e-12 / MagneticConstant);

    public static readonly FieldUnit WattPerSquareMeter = new("W/m²", FieldQuantity.PowerDensity, Scale.Linear, 1);
    public static readonly FieldUnit MilliwattPerSquareCentimeter = new("mW/cm²", FieldQuantity.PowerDensity, Scale.Linear, 10);
    public static readonly FieldUnit MicrowattPerSquareCentimeter = new("µW/cm²", FieldQuantity.PowerDensity, Scale.Linear, 1e-2);

    /// <summary>
    /// All units in the order in which they are shown in the user interface.
    /// </summary>
    public static IReadOnlyList<FieldUnit> All { get; } =
    [
        VoltPerMeter, MillivoltPerMeter, MicrovoltPerMeter, DecibelMicrovoltPerMeter,
        AmperePerMeter, MilliamperePerMeter, MicroamperePerMeter, DecibelMicroamperePerMeter, Microtesla, DecibelPicotesla,
        WattPerSquareMeter, MilliwattPerSquareCentimeter, MicrowattPerSquareCentimeter,
    ];

    private FieldUnit(string symbol, FieldQuantity quantity, Scale scale, double referenceValue)
    {
        Symbol = symbol;
        Quantity = quantity;
        Scale = scale;
        ReferenceValue = referenceValue;
    }

    public string Symbol { get; }

    public FieldQuantity Quantity { get; }

    public Scale Scale { get; }

    /// <summary>
    /// For linear units, the size of one unit in V/m, A/m or W/m² (10 for mW/cm²).
    /// For logarithmic units, the value that corresponds to 0 dB (1 µV/m for dBµV/m).
    /// </summary>
    public double ReferenceValue { get; }

    public static FieldUnit FromSymbol(string symbol)
    {
        foreach (FieldUnit unit in All)
        {
            if (unit.Symbol == symbol)
            {
                return unit;
            }
        }

        throw new ArgumentException($"Unknown field unit \"{symbol}\".", nameof(symbol));
    }

    public override string ToString()
    {
        return Symbol;
    }
}

/// <summary>
/// Converts between the field units in the far field of free space, where E = Z₀ · H and S = E² / Z₀.
/// </summary>
/// <remarks>
/// In the near field, E and H are not linked by Z₀, so only units of the same quantity can be converted there.
/// </remarks>
public static class FieldConverter
{
    public static bool IsValidValue(double value, FieldUnit unit)
    {
        if (unit.Scale == Scale.Logarithmic)
        {
            return double.IsFinite(value);
        }

        return double.IsFinite(value) && value > 0;
    }

    /// <summary>
    /// The electric field strength in V/m that belongs to a value in any field unit.
    /// </summary>
    public static double ToVoltPerMeter(double value, FieldUnit unit)
    {
        if (!IsValidValue(value, unit))
        {
            throw new ArgumentOutOfRangeException(nameof(value), value, $"Not a valid value in {unit.Symbol}.");
        }

        double baseValue = unit.Scale == Scale.Linear
            ? value * unit.ReferenceValue
            : unit.ReferenceValue * FromDecibel(value, unit.Quantity);

        double voltPerMeter = unit.Quantity switch
        {
            FieldQuantity.Magnetic => baseValue * PhysicalConstants.FreeSpaceImpedance,
            FieldQuantity.PowerDensity => Math.Sqrt(baseValue * PhysicalConstants.FreeSpaceImpedance),
            _ => baseValue,
        };

        // A dB value like 10000 dBµV/m overflows to infinity, and −10000 dBµV/m underflows to zero.
        Guard.Positive(voltPerMeter);
        return voltPerMeter;
    }

    /// <summary>
    /// The value in a field unit for an electric field strength in V/m.
    /// </summary>
    public static double FromVoltPerMeter(double voltPerMeter, FieldUnit unit)
    {
        Guard.Positive(voltPerMeter);

        double baseValue = unit.Quantity switch
        {
            FieldQuantity.Magnetic => voltPerMeter / PhysicalConstants.FreeSpaceImpedance,
            FieldQuantity.PowerDensity => voltPerMeter * voltPerMeter / PhysicalConstants.FreeSpaceImpedance,
            _ => voltPerMeter,
        };

        double ratio = baseValue / unit.ReferenceValue;

        // A power density of a huge field overflows to infinity and of a tiny one underflows to zero.
        Guard.Positive(ratio);

        if (unit.Scale == Scale.Linear)
        {
            return ratio;
        }

        return unit.Quantity == FieldQuantity.PowerDensity
            ? Decibel.FromPowerRatio(ratio)
            : Decibel.FromAmplitudeRatio(ratio);
    }

    /// <summary>
    /// Field strengths are amplitudes and use 20·lg, a power density uses 10·lg.
    /// </summary>
    private static double FromDecibel(double decibel, FieldQuantity quantity)
    {
        return quantity == FieldQuantity.PowerDensity
            ? Decibel.ToPowerRatio(decibel)
            : Decibel.ToAmplitudeRatio(decibel);
    }
}
