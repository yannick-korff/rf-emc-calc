using System.Numerics;

namespace RfCalc.Core;

/// <summary>
/// A real capacitor with its series resistance (ESR) and series inductance (ESL).
/// </summary>
/// <remarks>
/// Z = ESR + j·(ω·ESL − 1 / (ω·C)). Below its self-resonance f₀ = 1 / (2π·√(ESL·C)), it acts as
/// a capacitor. At f₀, only the ESR is left. Above f₀, it acts as an inductor.
/// </remarks>
public sealed class DecouplingCapacitor
{
    public DecouplingCapacitor(double capacitanceFarad, double eslHenry, double esrOhm)
    {
        Guard.Positive(capacitanceFarad);
        Guard.Positive(eslHenry);
        Guard.NotNegative(esrOhm);

        CapacitanceFarad = capacitanceFarad;
        EslHenry = eslHenry;
        EsrOhm = esrOhm;
    }

    public double CapacitanceFarad { get; }

    public double EslHenry { get; }

    public double EsrOhm { get; }

    public double SelfResonanceHz => Reactance.ResonanceFrequency(EslHenry, CapacitanceFarad);

    public Complex Impedance(double frequencyHz)
    {
        double reactance = Reactance.OfInductor(frequencyHz, EslHenry) - Reactance.OfCapacitor(frequencyHz, CapacitanceFarad);
        return new Complex(EsrOhm, reactance);
    }
}

/// <summary>
/// The impedance of several decoupling capacitors in parallel.
/// </summary>
/// <remarks>
/// Between the self-resonances of two capacitors, the larger one already acts as an inductor
/// and the smaller one still as a capacitor. Together, they form a parallel resonant circuit,
/// so the impedance has a peak there, the anti-resonance. Only the ESR damps it.
/// This is why mixing capacitor values does not always help as much as expected.
/// </remarks>
public static class DecouplingNetwork
{
    public readonly record struct Peak(double FrequencyHz, double ImpedanceOhm);

    public static Complex Impedance(IEnumerable<DecouplingCapacitor> capacitors, double frequencyHz)
    {
        Complex admittance = 0;

        foreach (DecouplingCapacitor capacitor in capacitors)
        {
            admittance += 1 / capacitor.Impedance(frequencyHz);
        }

        return 1 / admittance;
    }

    /// <summary>
    /// Finds the anti-resonances as the local maxima of |Z| between the given frequencies.
    /// The frequencies are sampled on a log scale, so the result is accurate to about 1 %.
    /// </summary>
    public static IReadOnlyList<Peak> AntiResonances(
        IReadOnlyList<DecouplingCapacitor> capacitors,
        double lowestFrequencyHz,
        double highestFrequencyHz,
        int pointsPerDecade = 200)
    {
        Guard.Positive(lowestFrequencyHz);
        Guard.Positive(highestFrequencyHz);

        double decades = Math.Log10(highestFrequencyHz / lowestFrequencyHz);
        int pointCount = (int)Math.Ceiling(decades * pointsPerDecade);

        var frequencies = new double[pointCount + 1];
        var magnitudes = new double[pointCount + 1];

        for (int index = 0; index <= pointCount; index++)
        {
            frequencies[index] = lowestFrequencyHz * Math.Pow(10, (double)index / pointsPerDecade);
            magnitudes[index] = Impedance(capacitors, frequencies[index]).Magnitude;
        }

        var peaks = new List<Peak>();

        for (int index = 1; index < pointCount; index++)
        {
            if (magnitudes[index] > magnitudes[index - 1] && magnitudes[index] >= magnitudes[index + 1])
            {
                peaks.Add(new Peak(frequencies[index], magnitudes[index]));
            }
        }

        return peaks;
    }
}
