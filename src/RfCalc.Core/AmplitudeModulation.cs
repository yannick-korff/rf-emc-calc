namespace RfCalc.Core;

/// <summary>
/// Describes how amplitude modulation (AM) with a sinusoidal modulation signal
/// changes the levels of a carrier.
/// </summary>
/// <remarks>
/// All factors refer to the unmodulated carrier. This is also the way the test level
/// is defined in IEC 61000-4-3 and IEC 61000-4-6: the level is set with the
/// unmodulated carrier, then the carrier is modulated with 80 % AM at 1 kHz.
/// The modulation depth m is given as a fraction, so 80 % corresponds to m = 0.8.
/// </remarks>
public static class AmplitudeModulation
{
    /// <summary>
    /// The modulation depth used for immunity tests according to IEC 61000-4-3 and IEC 61000-4-6.
    /// </summary>
    public const double ImmunityTestDepth = 0.8;

    /// <summary>
    /// The modulation depth must be between 0 (no modulation) and 1 (100 %).
    /// Above 1, the carrier is overmodulated and the envelope is distorted.
    /// </summary>
    public static bool IsValidDepth(double depth)
    {
        return double.IsFinite(depth) && depth >= 0 && depth <= 1;
    }

    /// <summary>
    /// The peak amplitude of the envelope relative to the carrier amplitude.
    /// It applies to voltage, current and field strength alike.
    /// </summary>
    public static double PeakAmplitudeFactor(double depth)
    {
        CheckDepth(depth);
        return 1 + depth;
    }

    /// <summary>
    /// The peak envelope power (PEP) relative to the carrier power.
    /// The power is proportional to the square of the amplitude, so (1 + m)² applies.
    /// </summary>
    public static double PeakEnvelopePowerFactor(double depth)
    {
        double amplitudeFactor = PeakAmplitudeFactor(depth);
        return amplitudeFactor * amplitudeFactor;
    }

    /// <summary>
    /// The average power relative to the carrier power. The two sidebands each carry
    /// m² / 4 of the carrier power, so 1 + m² / 2 applies.
    /// </summary>
    public static double AveragePowerFactor(double depth)
    {
        CheckDepth(depth);
        return 1 + depth * depth / 2;
    }

    /// <summary>
    /// The RMS value of voltage or current relative to the carrier.
    /// It follows from the average power, because the RMS value is proportional to √P.
    /// </summary>
    public static double RmsFactor(double depth)
    {
        return Math.Sqrt(AveragePowerFactor(depth));
    }

    private static void CheckDepth(double depth)
    {
        if (!IsValidDepth(depth))
        {
            throw new ArgumentOutOfRangeException(nameof(depth), depth, "The modulation depth must be between 0 and 1.");
        }
    }
}
