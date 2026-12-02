namespace RfCalc.Core;

/// <summary>
/// Links the rise time of an edge to the bandwidth it needs.
/// </summary>
/// <remarks>
/// For a system with one dominant pole, like an RC low-pass or most oscilloscopes,
/// the 10–90 % rise time and the 3 dB bandwidth are linked by BW = 0.35 / t_r.
/// The knee frequency 0.5 / t_r is a rule of thumb for digital signals: the spectrum
/// above it is weak enough to be neglected for the signal shape, but not for the emission.
/// </remarks>
public static class RiseTime
{
    /// <summary>
    /// The product of the 3 dB bandwidth and the 10–90 % rise time for one dominant pole,
    /// exactly ln(9) / 2π ≈ 0.35.
    /// </summary>
    public static readonly double BandwidthRiseTimeProduct = Math.Log(9) / (2 * Math.PI);

    public const double KneeFrequencyFactor = 0.5;

    public static double BandwidthHzFromRiseTime(double riseTimeSecond)
    {
        Guard.Positive(riseTimeSecond);
        return BandwidthRiseTimeProduct / riseTimeSecond;
    }

    public static double RiseTimeSecondFromBandwidth(double bandwidthHz)
    {
        Guard.Positive(bandwidthHz);
        return BandwidthRiseTimeProduct / bandwidthHz;
    }

    public static double KneeFrequencyHz(double riseTimeSecond)
    {
        Guard.Positive(riseTimeSecond);
        return KneeFrequencyFactor / riseTimeSecond;
    }
}
