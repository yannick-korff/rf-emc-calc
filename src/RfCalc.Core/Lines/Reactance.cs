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
///
/// L = 0 and C = 0 are allowed, because both are useful limits: L = 0 stands for an ideal
/// capacitor without ESL, and C = 0 stands for an open circuit. Their results are infinite
/// in some cases, which is returned as infinity.
/// </remarks>
public static class Reactance
{
    public static double OfInductorOhm(double frequencyHz, double inductanceHenry)
    {
        Guard.Positive(frequencyHz);
        Guard.NotNegative(inductanceHenry);

        return 2 * Math.PI * frequencyHz * inductanceHenry;
    }

    /// <summary>
    /// For C = 0, the capacitor is an open circuit, so its reactance is infinite.
    /// </summary>
    public static double OfCapacitorOhm(double frequencyHz, double capacitanceFarad)
    {
        Guard.Positive(frequencyHz);
        Guard.NotNegative(capacitanceFarad);

        if (capacitanceFarad == 0)
        {
            return double.PositiveInfinity;
        }

        return 1 / (2 * Math.PI * frequencyHz * capacitanceFarad);
    }

    /// <summary>
    /// The magnitude of the impedance of L and C in series, |X_L − X_C|. Losses are not included,
    /// so it drops to zero at the resonance frequency.
    /// </summary>
    public static double OfSeriesCircuitOhm(double frequencyHz, double inductanceHenry, double capacitanceFarad)
    {
        return Math.Abs(OfInductorOhm(frequencyHz, inductanceHenry) - OfCapacitorOhm(frequencyHz, capacitanceFarad));
    }

    /// <summary>
    /// Without inductance or without capacitance, there is no resonance at any finite frequency,
    /// so infinity is returned.
    /// </summary>
    public static double ResonanceFrequencyHz(double inductanceHenry, double capacitanceFarad)
    {
        Guard.NotNegative(inductanceHenry);
        Guard.NotNegative(capacitanceFarad);

        if (inductanceHenry == 0 || capacitanceFarad == 0)
        {
            return double.PositiveInfinity;
        }

        return 1 / (2 * Math.PI * Math.Sqrt(inductanceHenry * capacitanceFarad));
    }

    /// <summary>
    /// The capacitance that resonates with the inductance at f₀: C = 1 / ((2π·f₀)² · L).
    /// </summary>
    public static double CapacitanceForResonanceFarad(double resonanceHz, double inductanceHenry)
    {
        Guard.Positive(resonanceHz);
        Guard.Positive(inductanceHenry);

        double angularFrequency = 2 * Math.PI * resonanceHz;
        return 1 / (angularFrequency * angularFrequency * inductanceHenry);
    }

    /// <summary>
    /// The inductance that resonates with the capacitance at f₀: L = 1 / ((2π·f₀)² · C).
    /// The formula is the same as for the capacitance, because only the product L·C counts.
    /// </summary>
    public static double InductanceForResonanceHenry(double resonanceHz, double capacitanceFarad)
    {
        return CapacitanceForResonanceFarad(resonanceHz, capacitanceFarad);
    }
}
