namespace RfCalc.Core;

/// <summary>
/// Converts voltage, current and power levels into each other.
/// All values are RMS values. The quantities are linked via the impedance R,
/// so U = I · R and P = U² / R apply.
/// </summary>
/// <remarks>
/// Every conversion is done in two steps. First, the value is converted into volts,
/// then the volts are converted into the target unit. This keeps the number of
/// conversion paths small, because every unit only needs a way to and from volts.
/// </remarks>
public static class LevelConverter
{
    public static double Convert(double value, LevelUnit fromUnit, LevelUnit toUnit, double impedanceOhm)
    {
        double volts = ToVolts(value, fromUnit, impedanceOhm);
        return FromVolts(volts, toUnit, impedanceOhm);
    }

    /// <summary>
    /// Checks whether a value can be converted. Linear values must be greater than zero,
    /// because a quantity of zero has no level in dB.
    /// </summary>
    public static bool IsValidValue(double value, LevelUnit unit)
    {
        if (!double.IsFinite(value))
        {
            return false;
        }

        if (unit.Scale == Scale.Linear)
        {
            return value > 0;
        }

        return true;
    }

    public static bool IsValidImpedance(double impedanceOhm)
    {
        return double.IsFinite(impedanceOhm) && impedanceOhm > 0;
    }

    public static double ToVolts(double value, LevelUnit unit, double impedanceOhm)
    {
        CheckValue(value, unit);
        Guard.Positive(impedanceOhm);

        double linearValue = ToLinearValue(value, unit);

        switch (unit.Quantity)
        {
            case Quantity.Voltage:
                return linearValue;

            case Quantity.Current:
                // U = I · R
                return linearValue * impedanceOhm;

            case Quantity.Power:
                // U = √(P · R)
                return Math.Sqrt(linearValue * impedanceOhm);

            default:
                throw new ArgumentOutOfRangeException(nameof(unit), unit.Quantity, "Unknown quantity.");
        }
    }

    public static double FromVolts(double volts, LevelUnit unit, double impedanceOhm)
    {
        Guard.Positive(volts);
        Guard.Positive(impedanceOhm);

        switch (unit.Quantity)
        {
            case Quantity.Voltage:
                return FromLinearValue(volts, unit);

            case Quantity.Current:
                // I = U / R
                return FromLinearValue(volts / impedanceOhm, unit);

            case Quantity.Power:
                // P = U² / R
                return FromLinearValue(volts * volts / impedanceOhm, unit);

            default:
                throw new ArgumentOutOfRangeException(nameof(unit), unit.Quantity, "Unknown quantity.");
        }
    }

    /// <summary>
    /// Converts a power in a power unit like dBm into watts. No impedance is needed for that.
    /// </summary>
    public static double ToWatts(double value, LevelUnit powerUnit)
    {
        CheckIsPowerUnit(powerUnit);
        CheckValue(value, powerUnit);

        return ToLinearValue(value, powerUnit);
    }

    public static double FromWatts(double watts, LevelUnit powerUnit)
    {
        CheckIsPowerUnit(powerUnit);
        Guard.Positive(watts);

        return FromLinearValue(watts, powerUnit);
    }

    /// <summary>
    /// Converts a value into volts, amperes or watts, depending on the quantity of the unit.
    /// </summary>
    private static double ToLinearValue(double value, LevelUnit unit)
    {
        if (unit.Scale == Scale.Linear)
        {
            return value * unit.ReferenceValue;
        }

        double ratio = unit.Quantity == Quantity.Power
            ? Decibel.ToPowerRatio(value)
            : Decibel.ToAmplitudeRatio(value);

        return ratio * unit.ReferenceValue;
    }

    /// <summary>
    /// Converts volts, amperes or watts into the given unit. This is the reverse of <see cref="ToLinearValue"/>.
    /// </summary>
    private static double FromLinearValue(double linearValue, LevelUnit unit)
    {
        double ratio = linearValue / unit.ReferenceValue;

        if (unit.Scale == Scale.Linear)
        {
            return ratio;
        }

        return unit.Quantity == Quantity.Power
            ? Decibel.FromPowerRatio(ratio)
            : Decibel.FromAmplitudeRatio(ratio);
    }

    private static void CheckValue(double value, LevelUnit unit)
    {
        if (!IsValidValue(value, unit))
        {
            throw new ArgumentOutOfRangeException(nameof(value), value, $"The value is not valid for the unit {unit.Symbol}.");
        }
    }

    private static void CheckIsPowerUnit(LevelUnit unit)
    {
        if (unit.Quantity != Quantity.Power)
        {
            throw new ArgumentException($"{unit.Symbol} is not a power unit.", nameof(unit));
        }
    }
}
