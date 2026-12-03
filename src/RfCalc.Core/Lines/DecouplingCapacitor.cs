using System.Numerics;

namespace RfCalc.Core;

/// <summary>
/// A real capacitor with its series resistance (ESR) and series inductance (ESL).
/// </summary>
/// <remarks>
/// Z = ESR + j·(ω·ESL − 1 / (ω·C)). Below its self-resonance f₀ = 1 / (2π·√(ESL·C)), it acts as
/// a capacitor. At f₀, only the ESR is left. Above f₀, it acts as an inductor.
///
/// The ESR must be greater than zero. Without it, the impedance at f₀ would be zero and the
/// anti-resonance with another capacitor infinitely high, which no real capacitor reaches.
/// </remarks>
public sealed class DecouplingCapacitor
{
    public DecouplingCapacitor(double capacitanceFarad, double eslHenry, double esrOhm)
    {
        Guard.Positive(capacitanceFarad);
        Guard.Positive(eslHenry);
        Guard.Positive(esrOhm);

        CapacitanceFarad = capacitanceFarad;
        EslHenry = eslHenry;
        EsrOhm = esrOhm;
    }

    public double CapacitanceFarad { get; }

    public double EslHenry { get; }

    public double EsrOhm { get; }

    public double SelfResonanceHz => Reactance.ResonanceFrequencyHz(EslHenry, CapacitanceFarad);

    /// <summary>
    /// Several equal capacitors in parallel act like one with n times the capacitance
    /// and an n-th of the ESL and the ESR. The self-resonance stays the same.
    /// </summary>
    public DecouplingCapacitor InParallel(int count)
    {
        if (count < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(count), count, "At least one capacitor is needed.");
        }

        return new DecouplingCapacitor(CapacitanceFarad * count, EslHenry / count, EsrOhm / count);
    }

    public Complex Impedance(double frequencyHz)
    {
        double reactance = Reactance.OfInductorOhm(frequencyHz, EslHenry) - Reactance.OfCapacitorOhm(frequencyHz, CapacitanceFarad);
        return new Complex(EsrOhm, reactance);
    }
}

/// <summary>
/// The impedance of several decoupling capacitors in parallel.
/// </summary>
/// <remarks>
/// Between the self-resonances of two capacitors, the larger one already acts as an inductor
/// and the smaller one still as a capacitor. Together, they form a parallel resonant circuit,
/// so the impedance has a peak there, the anti-resonance. In this model, only the ESR damps it.
/// This is why mixing capacitor values does not always help as much as expected.
/// </remarks>
public static class DecouplingNetwork
{
    public readonly record struct Peak(double FrequencyHz, double ImpedanceOhm);

    /// <summary>
    /// A frequency range in which |Z| stays below a target impedance. A range that reaches the lowest
    /// or the highest frequency of the search may go on beyond it, which the two flags tell.
    /// </summary>
    public readonly record struct Range(double LowerHz, double UpperHz, bool IsLowerAtLimit = false, bool IsUpperAtLimit = false);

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
    /// </summary>
    /// <remarks>
    /// The frequencies are first sampled on a log scale to find each peak roughly. With a small ESR,
    /// a peak is narrower than one step, and the nearest sample can be far below its top, for example
    /// 30 Ω instead of 68 Ω. So each peak is then searched exactly between its two neighbor samples.
    /// </remarks>
    public static IReadOnlyList<Peak> AntiResonances(
        IReadOnlyList<DecouplingCapacitor> capacitors,
        double lowestFrequencyHz,
        double highestFrequencyHz,
        int pointsPerDecade = 200)
    {
        Guard.Positive(lowestFrequencyHz);
        Guard.Positive(highestFrequencyHz);

        if (highestFrequencyHz <= lowestFrequencyHz || pointsPerDecade < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(highestFrequencyHz),
                "The highest frequency must be above the lowest, with at least one point per decade.");
        }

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
                peaks.Add(FindPeakBetween(capacitors, frequencies[index - 1], frequencies[index + 1]));
            }
        }

        return peaks;
    }

    /// <summary>
    /// Finds the frequency ranges in which |Z| is below the target impedance.
    /// </summary>
    /// <remarks>
    /// This is the target impedance method for power distribution networks: the supply stays stable
    /// as long as its impedance is below U_ripple / I_transient. A range that reaches the lowest or the
    /// highest frequency is cut there. The edges are first found between two samples and then searched
    /// exactly by bisection.
    ///
    /// A narrow anti-resonance can lie between two samples and reach above the target, although both
    /// samples are below it. So the exact peaks of <see cref="AntiResonances"/> are added to the samples.
    /// </remarks>
    public static IReadOnlyList<Range> RangesBelow(
        IReadOnlyList<DecouplingCapacitor> capacitors,
        double targetOhm,
        double lowestFrequencyHz,
        double highestFrequencyHz,
        int pointsPerDecade = 200)
    {
        Guard.Positive(targetOhm);
        Guard.Positive(lowestFrequencyHz);
        Guard.Positive(highestFrequencyHz);

        double decades = Math.Log10(highestFrequencyHz / lowestFrequencyHz);
        int pointCount = (int)Math.Ceiling(decades * pointsPerDecade);

        var frequencies = new List<double>();

        for (int index = 0; index <= pointCount; index++)
        {
            frequencies.Add(Math.Min(lowestFrequencyHz * Math.Pow(10, (double)index / pointsPerDecade), highestFrequencyHz));
        }

        foreach (Peak peak in AntiResonances(capacitors, lowestFrequencyHz, highestFrequencyHz, pointsPerDecade))
        {
            frequencies.Add(peak.FrequencyHz);
        }

        frequencies.Sort();

        var ranges = new List<Range>();
        double? rangeStartHz = null;
        bool isStartAtLimit = false;
        double previousHz = lowestFrequencyHz;

        for (int index = 0; index < frequencies.Count; index++)
        {
            double frequencyHz = frequencies[index];
            bool isBelow = IsBelow(frequencyHz);

            if (isBelow && rangeStartHz is null)
            {
                isStartAtLimit = index == 0;
                rangeStartHz = isStartAtLimit ? frequencyHz : FindCrossing(previousHz, frequencyHz);
            }
            else if (!isBelow && rangeStartHz is double startHz)
            {
                ranges.Add(new Range(startHz, FindCrossing(previousHz, frequencyHz), isStartAtLimit));
                rangeStartHz = null;
            }

            previousHz = frequencyHz;
        }

        if (rangeStartHz is double openStartHz)
        {
            ranges.Add(new Range(openStartHz, highestFrequencyHz, isStartAtLimit, IsUpperAtLimit: true));
        }

        return ranges;

        bool IsBelow(double frequencyHz) => Impedance(capacitors, frequencyHz).Magnitude < targetOhm;

        // Between the two frequencies, |Z| crosses the target. 60 halvings make the interval far
        // smaller than the precision of a double.
        double FindCrossing(double lowerHz, double upperHz)
        {
            bool isLowerBelow = IsBelow(lowerHz);

            for (int step = 0; step < 60; step++)
            {
                double middleHz = Math.Sqrt(lowerHz * upperHz);

                if (IsBelow(middleHz) == isLowerBelow)
                {
                    lowerHz = middleHz;
                }
                else
                {
                    upperHz = middleHz;
                }
            }

            return Math.Sqrt(lowerHz * upperHz);
        }
    }

    /// <summary>
    /// Finds the maximum of |Z| between two frequencies with a golden-section search on a log scale.
    /// </summary>
    /// <remarks>
    /// Each step compares |Z| at two points inside the interval and drops the part that cannot hold
    /// the maximum. The interval shrinks by the factor 0.618 per step, so after 80 steps it is far
    /// smaller than the precision of a double.
    /// </remarks>
    private static Peak FindPeakBetween(IReadOnlyList<DecouplingCapacitor> capacitors, double lowerHz, double upperHz)
    {
        const double GoldenRatio = 0.6180339887498949;
        const int StepCount = 80;

        double lowerLog = Math.Log(lowerHz);
        double upperLog = Math.Log(upperHz);

        for (int step = 0; step < StepCount; step++)
        {
            double width = upperLog - lowerLog;
            double leftLog = upperLog - GoldenRatio * width;
            double rightLog = lowerLog + GoldenRatio * width;

            if (MagnitudeAt(leftLog) < MagnitudeAt(rightLog))
            {
                lowerLog = leftLog;
            }
            else
            {
                upperLog = rightLog;
            }
        }

        double peakHz = Math.Exp((lowerLog + upperLog) / 2);
        return new Peak(peakHz, Impedance(capacitors, peakHz).Magnitude);

        double MagnitudeAt(double logFrequency) => Impedance(capacitors, Math.Exp(logFrequency)).Magnitude;
    }
}
