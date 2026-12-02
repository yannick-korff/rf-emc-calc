namespace RfCalc.Core;

/// <summary>
/// An RC low-pass or high-pass of the first order.
/// </summary>
/// <remarks>
/// The corner is f_c = 1 / (2π·R·C), where the signal is 3 dB down. A low-pass lets the
/// frequencies below f_c through and falls with 20 dB per decade above it. A high-pass is the
/// mirror image: it lets the frequencies above f_c through and falls with 20 dB per decade below it.
///
/// A frequency alone does not fix R and C, because only their product counts. So one of them
/// is chosen, and the other one follows from the corner.
/// </remarks>
public static class RcFilter
{
    public static double CornerFrequencyHz(double resistanceOhm, double capacitanceFarad)
    {
        Guard.Positive(resistanceOhm);
        Guard.Positive(capacitanceFarad);

        return 1 / (2 * Math.PI * resistanceOhm * capacitanceFarad);
    }

    /// <summary>
    /// The capacitor that gives the corner with the chosen resistor: C = 1 / (2π·f_c·R).
    /// </summary>
    public static double CapacitanceFaradForCorner(double cornerFrequencyHz, double resistanceOhm)
    {
        Guard.Positive(cornerFrequencyHz);
        Guard.Positive(resistanceOhm);

        return 1 / (2 * Math.PI * cornerFrequencyHz * resistanceOhm);
    }

    /// <summary>
    /// The attenuation of the first order: 10·lg(1 + Ω²), with Ω = f / f_c for a low-pass
    /// and Ω = f_c / f for a high-pass.
    /// </summary>
    public static double AttenuationDb(FilterType type, double frequencyHz, double cornerFrequencyHz)
    {
        if (type != FilterType.LowPass && type != FilterType.HighPass)
        {
            throw new ArgumentOutOfRangeException(nameof(type), type, "An RC filter of the first order is a low-pass or a high-pass.");
        }

        double normalizedFrequency = LadderFilter.NormalizedFrequency(type, frequencyHz, cornerFrequencyHz, bandwidthHz: 0);
        return Decibel.FromPowerRatio(1 + normalizedFrequency * normalizedFrequency);
    }
}
