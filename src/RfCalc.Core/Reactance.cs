namespace RfCalc.Core;

/// <summary>
/// Calculates the reactance of inductors and capacitors and the resonance frequency of both.
/// </summary>
/// <remarks>
/// The reactance of an inductor rises with the frequency: X_L = 2π·f·L.
/// The reactance of a capacitor falls with the frequency: X_C = 1 / (2π·f·C).
/// At the resonance frequency f₀ = 1 / (2π·√(L·C)), both are equal.
///
/// A real capacitor has a small series inductance (ESL), for example from its leads.
/// Above its self-resonance, it acts as an inductor, which is why a decoupling capacitor
/// only works up to a certain frequency.
/// </remarks>
public static class Reactance
{
    public static double OfInductor(double frequencyHz, double inductanceHenry)
    {
        Guard.Positive(frequencyHz);
        Guard.Positive(inductanceHenry);

        return 2 * Math.PI * frequencyHz * inductanceHenry;
    }

    public static double OfCapacitor(double frequencyHz, double capacitanceFarad)
    {
        Guard.Positive(frequencyHz);
        Guard.Positive(capacitanceFarad);

        return 1 / (2 * Math.PI * frequencyHz * capacitanceFarad);
    }

    /// <summary>
    /// The magnitude of the impedance of L and C in series, |X_L − X_C|. Losses are not included,
    /// so it drops to zero at the resonance frequency.
    /// </summary>
    public static double OfSeriesCircuit(double frequencyHz, double inductanceHenry, double capacitanceFarad)
    {
        return Math.Abs(OfInductor(frequencyHz, inductanceHenry) - OfCapacitor(frequencyHz, capacitanceFarad));
    }

    public static double ResonanceFrequency(double inductanceHenry, double capacitanceFarad)
    {
        Guard.Positive(inductanceHenry);
        Guard.Positive(capacitanceFarad);

        return 1 / (2 * Math.PI * Math.Sqrt(inductanceHenry * capacitanceFarad));
    }
}
