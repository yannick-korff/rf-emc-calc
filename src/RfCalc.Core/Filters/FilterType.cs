namespace RfCalc.Core;

/// <summary>
/// The shape of the response of an LC filter.
/// </summary>
public enum FilterResponse
{
    /// <summary>
    /// Maximally flat in the passband. The corner frequency is the −3 dB point.
    /// </summary>
    Butterworth,

    /// <summary>
    /// A ripple in the passband for a steeper slope. The corner frequency is the end of the ripple band.
    /// </summary>
    Chebyshev,
}

/// <summary>
/// The kind of filter. The LC filter offers all four, the RC filter only a low-pass and a high-pass.
/// </summary>
public enum FilterType
{
    LowPass,
    HighPass,
    BandPass,
    BandStop,
}
