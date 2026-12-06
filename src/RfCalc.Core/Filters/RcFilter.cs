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
///
/// For the low-pass, the resistance of the source is part of R. The high-pass assumes a source with 0 Ω.
/// Its output is taken across R alone, so a source resistance R_s would not simply add to R: the corner
/// would be 1 / (2π·(R + R_s)·C), and the passband would lose 20·lg((R + R_s) / R). A load R_L at the output is in parallel to
/// the capacitor of the low-pass or to the resistor of the high-pass. Both then see R ∥ R_L, which
/// moves the corner up. The low-pass also divides the signal by R_L / (R + R_L) in the passband.
/// The corner, R ∥ R_L and C for a corner come from FirstOrderCorner in calc-kit.
/// </remarks>
public static class RcFilter
{
    /// <summary>
    /// The loss in the passband that the load causes. Only the low-pass has it, because R and R_L
    /// form a voltage divider. The high-pass passes the signal through C without loss.
    /// </summary>
    public static double PassbandLossDb(FilterType type, double resistanceOhm, double? loadOhm)
    {
        Guard.Positive(resistanceOhm);

        if (type != FilterType.LowPass || loadOhm is not double load)
        {
            return 0;
        }

        Guard.Positive(load);
        return Decibel.FromAmplitudeRatio((resistanceOhm + load) / load);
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
