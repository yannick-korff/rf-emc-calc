namespace RfCalc.Core;

/// <summary>
/// The shape of the frequency response, which sets the product of bandwidth and rise time.
/// </summary>
public enum StepResponse
{
    /// <summary>
    /// One dominant pole, like an RC low-pass. Oscilloscopes up to about 1 GHz come close to it,
    /// because their response is nearly Gaussian, which gives almost the same product.
    /// </summary>
    SinglePole,

    /// <summary>
    /// A flat response with a steep roll-off, as in fast oscilloscopes above about 1 GHz.
    /// </summary>
    Flat,
}

/// <summary>
/// How the rise time is measured: between 10 % and 90 % or between 20 % and 80 % of the step.
/// </summary>
public enum RiseTimeDefinition
{
    TenToNinety,
    TwentyToEighty,
}

/// <summary>
/// Links the rise time of an edge to the bandwidth it needs.
/// </summary>
/// <remarks>
/// For one dominant pole, the step response is 1 − e^(−t/RC). It needs RC·ln 9 from 10 % to 90 %,
/// and the 3 dB bandwidth is 1 / (2π·RC), so BW = ln 9 / (2π·t_r) ≈ 0.35 / t_r. A flat response
/// gives a slower edge for the same bandwidth: the product is about 0.4 to 0.45 (Keysight application notes).
///
/// The 20–80 % time is converted with the edge of one pole: it needs RC·ln 4, so the 10–90 % time
/// is ln 9 / ln 4 ≈ 1.58 times as long. For other edge shapes, this is an estimate.
///
/// The knee frequency 0.5 / t_r (Johnson and Graham) is a rule of thumb for signal integrity:
/// most of the energy of the edge lies below it. For the emission, the spectrum above it can still matter.
/// </remarks>
public static class RiseTime
{
    /// <summary>
    /// The product of the 3 dB bandwidth and the 10–90 % rise time for one pole, exactly ln(9) / 2π ≈ 0.35.
    /// </summary>
    public static readonly double SinglePoleProduct = Math.Log(9) / (2 * Math.PI);

    /// <summary>
    /// The product for a flat response, the upper end of the usual 0.4 to 0.45.
    /// </summary>
    public const double FlatProduct = 0.45;

    /// <summary>
    /// The 10–90 % time divided by the 20–80 % time for the edge of one pole.
    /// </summary>
    public static readonly double TenToNinetyPerTwentyToEighty = Math.Log(9) / Math.Log(4);

    public const double KneeFrequencyFactor = 0.5;

    public static double BandwidthRiseTimeProduct(StepResponse response)
    {
        return response == StepResponse.Flat ? FlatProduct : SinglePoleProduct;
    }

    /// <summary>
    /// Converts a rise time of either definition into the 10–90 % rise time.
    /// </summary>
    public static double TenToNinetySecond(double riseTimeSecond, RiseTimeDefinition definition)
    {
        Guard.Positive(riseTimeSecond);

        return definition == RiseTimeDefinition.TwentyToEighty
            ? riseTimeSecond * TenToNinetyPerTwentyToEighty
            : riseTimeSecond;
    }

    /// <summary>
    /// Converts the 10–90 % rise time into the 20–80 % rise time.
    /// </summary>
    public static double TwentyToEightySecond(double tenToNinetySecond)
    {
        Guard.Positive(tenToNinetySecond);
        return tenToNinetySecond / TenToNinetyPerTwentyToEighty;
    }

    public static double BandwidthHzFromRiseTime(double tenToNinetySecond, StepResponse response = StepResponse.SinglePole)
    {
        Guard.Positive(tenToNinetySecond);
        return BandwidthRiseTimeProduct(response) / tenToNinetySecond;
    }

    /// <summary>
    /// The 10–90 % rise time for a bandwidth.
    /// </summary>
    public static double RiseTimeSecondFromBandwidth(double bandwidthHz, StepResponse response = StepResponse.SinglePole)
    {
        Guard.Positive(bandwidthHz);
        return BandwidthRiseTimeProduct(response) / bandwidthHz;
    }

    public static double KneeFrequencyHz(double tenToNinetySecond)
    {
        Guard.Positive(tenToNinetySecond);
        return KneeFrequencyFactor / tenToNinetySecond;
    }
}
