namespace RfCalc.Core;

/// <summary>
/// Converts between RMS and peak values of a sinusoidal signal.
/// For a sine, the peak value is √2 times the RMS value.
/// </summary>
public static class SineWave
{
    /// <summary>
    /// The crest factor is the ratio of the peak value to the RMS value.
    /// </summary>
    public static readonly double CrestFactor = Math.Sqrt(2);

    public static double PeakFromRms(double rmsValue)
    {
        return rmsValue * CrestFactor;
    }

    public static double RmsFromPeak(double peakValue)
    {
        return peakValue / CrestFactor;
    }
}
