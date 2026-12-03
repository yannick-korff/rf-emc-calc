using System.Numerics;

namespace RfCalc.Core;

/// <summary>
/// Where the shunt element of an L network sits.
/// </summary>
public enum ShuntPosition
{
    /// <summary>
    /// The shunt element is across the load, the series element is on the source side.
    /// Possible if R_L² + X_L² ≥ Z₀·R_L, so always if the load resistance is higher than the source resistance.
    /// </summary>
    AtLoad,

    /// <summary>
    /// The series element is at the load, the shunt element is across the source.
    /// Possible if the load resistance is not higher than the source resistance.
    /// </summary>
    AtSource,
}

/// <summary>
/// One solution of an L matching network: a series reactance and a shunt susceptance.
/// </summary>
/// <remarks>
/// The values do not depend on the frequency. Only the component values do, which
/// <see cref="LumpedElement"/> calculates from them. A value of 0 means that the element is not needed.
/// </remarks>
public sealed class LMatchingSolution
{
    public LMatchingSolution(ShuntPosition shuntPosition, double seriesReactanceOhm, double shuntSusceptanceSiemens)
    {
        ShuntPosition = shuntPosition;
        SeriesReactanceOhm = seriesReactanceOhm;
        ShuntSusceptanceSiemens = shuntSusceptanceSiemens;
    }

    public ShuntPosition ShuntPosition { get; }

    /// <summary>
    /// Positive for an inductor, negative for a capacitor.
    /// </summary>
    public double SeriesReactanceOhm { get; }

    /// <summary>
    /// Positive for a capacitor, negative for an inductor.
    /// </summary>
    public double ShuntSusceptanceSiemens { get; }
}

/// <summary>
/// Designs an L matching network with one series and one shunt element, which matches
/// a load Z = R + jX to a source resistance, usually 50 Ω.
/// </summary>
/// <remarks>
/// Each of the two arrangements gives two solutions, one with each sign of the square root.
/// Often only one arrangement is possible, but for a load with R_L &lt; Z₀ and a large enough
/// reactance, both are, and there are four solutions. The formulas follow Pozar, Microwave
/// Engineering, chapter 5.1. A pure reactance (R = 0) cannot be matched, because it takes no power.
/// </remarks>
public static class LMatchingNetwork
{
    public static bool CanMatch(double loadResistanceOhm, double loadReactanceOhm)
    {
        return double.IsFinite(loadResistanceOhm) && loadResistanceOhm > 0 && double.IsFinite(loadReactanceOhm);
    }

    public static IReadOnlyList<LMatchingSolution> Design(double loadResistanceOhm, double loadReactanceOhm, double sourceResistanceOhm)
    {
        if (!CanMatch(loadResistanceOhm, loadReactanceOhm))
        {
            throw new ArgumentOutOfRangeException(nameof(loadResistanceOhm), loadResistanceOhm, "The load resistance must be greater than 0 Ω.");
        }

        Guard.Positive(sourceResistanceOhm);

        // A load resistance that is only off by rounding from Z₀ is taken as Z₀. Otherwise, the tiny
        // difference would give a shunt element of henries, above and below Z₀ alike.
        if (IsCloseToSource(loadResistanceOhm, sourceResistanceOhm))
        {
            loadResistanceOhm = sourceResistanceOhm;
        }

        var solutions = new List<LMatchingSolution>();

        // At least one of the two arrangements is always possible.
        double magnitudeSquared = loadResistanceOhm * loadResistanceOhm + loadReactanceOhm * loadReactanceOhm;

        if (magnitudeSquared >= sourceResistanceOhm * loadResistanceOhm)
        {
            solutions.AddRange(DesignWithShuntAtLoad(loadResistanceOhm, loadReactanceOhm, sourceResistanceOhm));
        }

        if (loadResistanceOhm <= sourceResistanceOhm)
        {
            solutions.AddRange(DesignWithShuntAtSource(loadResistanceOhm, loadReactanceOhm, sourceResistanceOhm));
        }

        return WithoutDuplicates(WithoutRoundingResidue(solutions, sourceResistanceOhm), sourceResistanceOhm);
    }

    /// <summary>
    /// An element that is a billionth of Z₀ or less is a rounding residue of a solution with only one element.
    /// It is set to exactly 0, so the card does not list it and the solution counts as one element.
    /// </summary>
    private static List<LMatchingSolution> WithoutRoundingResidue(List<LMatchingSolution> solutions, double source)
    {
        const double Tolerance = 1e-9;
        var cleaned = new List<LMatchingSolution>();

        foreach (LMatchingSolution solution in solutions)
        {
            double series = Math.Abs(solution.SeriesReactanceOhm) < Tolerance * source ? 0 : solution.SeriesReactanceOhm;
            double shunt = Math.Abs(solution.ShuntSusceptanceSiemens) * source < Tolerance ? 0 : solution.ShuntSusceptanceSiemens;

            cleaned.Add(new LMatchingSolution(solution.ShuntPosition, series, shunt));
        }

        return cleaned;
    }

    /// <summary>
    /// At the limits, two solutions can be the same: if the square root is 0, both signs give the same
    /// solution, and if R already matches, only the reactance is compensated in both arrangements.
    /// </summary>
    private static List<LMatchingSolution> WithoutDuplicates(List<LMatchingSolution> solutions, double source)
    {
        var distinct = new List<LMatchingSolution>();

        foreach (LMatchingSolution solution in solutions)
        {
            if (!distinct.Any(kept => IsSame(kept, solution, source)))
            {
                distinct.Add(solution);
            }
        }

        return distinct;
    }

    /// <summary>
    /// The impedance seen from the source with the network in place. For a correct
    /// solution, it equals the source resistance. Used to check the design.
    /// </summary>
    public static Complex InputImpedance(LMatchingSolution solution, double loadResistanceOhm, double loadReactanceOhm)
    {
        var load = new Complex(loadResistanceOhm, loadReactanceOhm);
        var series = new Complex(0, solution.SeriesReactanceOhm);
        var shunt = new Complex(0, solution.ShuntSusceptanceSiemens);

        return solution.ShuntPosition == ShuntPosition.AtLoad
            ? series + 1 / (shunt + 1 / load)
            : 1 / (shunt + 1 / (load + series));
    }

    /// <summary>
    /// The quality factor Q of the node between the two elements, |X| / R of the impedance there.
    /// It tells how narrow the match is: the higher Q, the faster the match is lost away from the frequency.
    /// </summary>
    /// <remarks>
    /// For a resistive load, it is the known Q = √(R_high / R_low − 1) of an L network (Bowick, RF Circuit Design).
    /// Each arrangement moves the load in its first step onto the circle that leads to the center,
    /// R = Z₀ for a shunt at the load and G = 1/Z₀ for a series element at the load.
    /// </remarks>
    public static double NodeQualityFactor(LMatchingSolution solution, double loadResistanceOhm, double loadReactanceOhm)
    {
        var load = new Complex(loadResistanceOhm, loadReactanceOhm);

        // With only one element, there is no node between two elements. The bandwidth is then set by the
        // load itself, so its own Q is used. The same network gets the same Q in both arrangements.
        if (solution.SeriesReactanceOhm == 0 || solution.ShuntSusceptanceSiemens == 0)
        {
            return Math.Abs(loadReactanceOhm) / loadResistanceOhm;
        }

        Complex node = solution.ShuntPosition == ShuntPosition.AtLoad
            ? 1 / (1 / load + new Complex(0, solution.ShuntSusceptanceSiemens))
            : load + new Complex(0, solution.SeriesReactanceOhm);

        return Math.Abs(node.Imaginary) / node.Real;
    }

    /// <summary>
    /// The impedances seen from the source side while the two elements are added one after the
    /// other, starting at the load. Each element is added in small steps, so the path can be drawn
    /// in a Smith chart: a series element moves along a circle of constant resistance, a shunt
    /// element along a circle of constant conductance. The path ends at the source resistance.
    /// </summary>
    /// <remarks>
    /// The first element ends at the index <paramref name="pointsPerElement"/>, which is the
    /// corner of the path.
    /// </remarks>
    public static IReadOnlyList<Complex> ImpedancePath(
        LMatchingSolution solution,
        double loadResistanceOhm,
        double loadReactanceOhm,
        int pointsPerElement = 40)
    {
        var path = new List<Complex> { new(loadResistanceOhm, loadReactanceOhm) };

        // Seen from the load, the element next to the load comes first.
        if (solution.ShuntPosition == ShuntPosition.AtLoad)
        {
            AddShuntSteps(path, solution.ShuntSusceptanceSiemens, pointsPerElement);
            AddSeriesSteps(path, solution.SeriesReactanceOhm, pointsPerElement);
        }
        else
        {
            AddSeriesSteps(path, solution.SeriesReactanceOhm, pointsPerElement);
            AddShuntSteps(path, solution.ShuntSusceptanceSiemens, pointsPerElement);
        }

        return path;
    }

    /// <summary>
    /// A series reactance adds to the impedance: Z = Z_start + j·X.
    /// </summary>
    private static void AddSeriesSteps(List<Complex> path, double reactanceOhm, int steps)
    {
        Complex start = path[^1];

        for (int step = 1; step <= steps; step++)
        {
            path.Add(start + new Complex(0, reactanceOhm * step / steps));
        }
    }

    /// <summary>
    /// A shunt susceptance adds to the admittance: Y = Y_start + j·B, and Z = 1 / Y.
    /// </summary>
    private static void AddShuntSteps(List<Complex> path, double susceptanceSiemens, int steps)
    {
        Complex startAdmittance = 1 / path[^1];

        for (int step = 1; step <= steps; step++)
        {
            path.Add(1 / (startAdmittance + new Complex(0, susceptanceSiemens * step / steps)));
        }
    }

    /// <summary>
    /// The shunt element brings the conductance of the load to 1/Z₀, then the series element
    /// cancels the remaining reactance. Only called if R_L² + X_L² ≥ Z₀·R_L.
    /// </summary>
    private static List<LMatchingSolution> DesignWithShuntAtLoad(double resistance, double reactance, double source)
    {
        double magnitudeSquared = resistance * resistance + reactance * reactance;
        double root = Math.Sqrt(resistance / source) * Math.Sqrt(magnitudeSquared - source * resistance);

        var solutions = new List<LMatchingSolution>();

        foreach (double sign in new[] { 1.0, -1.0 })
        {
            double susceptance = (reactance + sign * root) / magnitudeSquared;

            // B = 0 happens if R matches, which Design ensures for an R that is only off by rounding.
            // Then the formula for X divides 0 by 0, and the series element alone has to cancel the reactance.
            // A very large load also has a tiny B, but there it is needed, so R must equal Z₀ as well.
            if (Math.Abs(susceptance * source) < 1e-6 && resistance == source)
            {
                solutions.Add(new LMatchingSolution(ShuntPosition.AtLoad, -reactance, 0));
                continue;
            }

            double seriesReactance = 1 / susceptance + reactance * source / resistance - source / (susceptance * resistance);

            solutions.Add(new LMatchingSolution(ShuntPosition.AtLoad, seriesReactance, susceptance));
        }

        return solutions;
    }

    /// <summary>
    /// The series element brings the resistance of the load, seen through the shunt element, up to Z₀.
    /// Only called if R_L ≤ Z₀.
    /// </summary>
    private static List<LMatchingSolution> DesignWithShuntAtSource(double resistance, double reactance, double source)
    {
        double seriesRoot = Math.Sqrt(resistance * (source - resistance));
        double shuntRoot = Math.Sqrt((source - resistance) / resistance) / source;

        var solutions = new List<LMatchingSolution>();

        foreach (double sign in new[] { 1.0, -1.0 })
        {
            solutions.Add(new LMatchingSolution(ShuntPosition.AtSource, sign * seriesRoot - reactance, sign * shuntRoot));
        }

        return solutions;
    }

    private static bool IsCloseToSource(double resistance, double source)
    {
        return Math.Abs(resistance - source) < 1e-6 * source;
    }

    /// <summary>
    /// Two solutions are the same if their elements differ by less than a billionth of Z₀.
    /// The two arrangements calculate the same solution in different ways, so it can differ by rounding.
    /// </summary>
    private static bool IsSame(LMatchingSolution first, LMatchingSolution second, double source)
    {
        const double Tolerance = 1e-9;

        return Math.Abs(first.SeriesReactanceOhm - second.SeriesReactanceOhm) < Tolerance * source
            && Math.Abs(first.ShuntSusceptanceSiemens - second.ShuntSusceptanceSiemens) * source < Tolerance;
    }
}
