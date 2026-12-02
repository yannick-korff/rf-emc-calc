namespace RfCalc.Core;

/// <summary>
/// Corner frequencies of simple filters and the order a filter needs for a given attenuation.
/// </summary>
/// <remarks>
/// An RC low-pass has the corner f_c = 1 / (2π·R·C) and falls with 20 dB per decade above it.
/// An LC low-pass has the corner f_c = 1 / (2π·√(L·C)) and falls with 40 dB per decade.
/// In general, each order adds 20 dB per decade.
///
/// A Butterworth filter of the order n has the attenuation A = 10·lg(1 + (f / f_c)^(2n)),
/// where f_c is the −3 dB frequency. The order needed for an attenuation A at the frequency f
/// follows from this formula by solving for n and rounding up.
/// </remarks>
public static class FilterOrder
{
    public const int MaximumOrder = 1000;

    public static double RcCornerFrequencyHz(double resistanceOhm, double capacitanceFarad)
    {
        Guard.Positive(resistanceOhm);
        Guard.Positive(capacitanceFarad);

        return 1 / (2 * Math.PI * resistanceOhm * capacitanceFarad);
    }

    public static double LcCornerFrequencyHz(double inductanceHenry, double capacitanceFarad)
    {
        Guard.Positive(inductanceHenry);
        Guard.Positive(capacitanceFarad);

        return Reactance.ResonanceFrequency(inductanceHenry, capacitanceFarad);
    }

    /// <summary>
    /// The attenuation of a Butterworth low-pass of the given order at a frequency.
    /// At the corner frequency, it is 3.01 dB for every order.
    /// </summary>
    public static double ButterworthAttenuationDb(int order, double frequencyHz, double cornerFrequencyHz)
    {
        CheckOrder(order);
        Guard.Positive(frequencyHz);
        Guard.Positive(cornerFrequencyHz);

        double normalizedFrequency = frequencyHz / cornerFrequencyHz;
        return Decibel.FromPowerRatio(1 + Math.Pow(normalizedFrequency, 2 * order));
    }

    /// <summary>
    /// Attenuation can only be reached above the corner frequency, in the stopband.
    /// </summary>
    public static bool CanReach(double frequencyHz, double cornerFrequencyHz)
    {
        return double.IsFinite(frequencyHz) && double.IsFinite(cornerFrequencyHz)
            && cornerFrequencyHz > 0 && frequencyHz > cornerFrequencyHz;
    }

    /// <summary>
    /// The smallest Butterworth order that reaches the attenuation at the frequency.
    /// </summary>
    public static int RequiredButterworthOrder(double attenuationDb, double frequencyHz, double cornerFrequencyHz)
    {
        Guard.Positive(attenuationDb);
        CheckReachable(frequencyHz, cornerFrequencyHz);

        // 10·lg(1 + x^(2n)) ≥ A  →  n ≥ lg(10^(A/10) − 1) / (2·lg x)
        double needed = Math.Log10(Decibel.ToPowerRatio(attenuationDb) - 1) / (2 * Math.Log10(frequencyHz / cornerFrequencyHz));
        return RoundUpToOrder(needed);
    }

    /// <summary>
    /// The order from the rule of thumb of 20 dB per decade and order. It is often one less than
    /// the Butterworth order, because the rule ignores the 3 dB at the corner.
    /// </summary>
    public static int RuleOfThumbOrder(double attenuationDb, double frequencyHz, double cornerFrequencyHz)
    {
        Guard.Positive(attenuationDb);
        CheckReachable(frequencyHz, cornerFrequencyHz);

        double decades = Math.Log10(frequencyHz / cornerFrequencyHz);
        return RoundUpToOrder(attenuationDb / (20 * decades));
    }

    /// <summary>
    /// Rounds up to a whole order. Very close to the corner, the result can get huge,
    /// so it is limited to <see cref="MaximumOrder"/>, which is far beyond any real filter.
    /// </summary>
    private static int RoundUpToOrder(double neededOrder)
    {
        return (int)Math.Clamp(Math.Ceiling(neededOrder), 1, MaximumOrder);
    }

    private static void CheckReachable(double frequencyHz, double cornerFrequencyHz)
    {
        if (!CanReach(frequencyHz, cornerFrequencyHz))
        {
            throw new ArgumentOutOfRangeException(nameof(frequencyHz), frequencyHz, "The frequency must be above the corner frequency.");
        }
    }

    private static void CheckOrder(int order)
    {
        if (order < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(order), order, "The order must be at least 1.");
        }
    }
}
