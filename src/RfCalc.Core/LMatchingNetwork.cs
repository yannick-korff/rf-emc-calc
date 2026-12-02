using System.Numerics;

namespace RfCalc.Core;

/// <summary>
/// Where the shunt element of an L network sits.
/// </summary>
public enum ShuntPosition
{
    /// <summary>
    /// The shunt element is across the load, the series element is on the source side.
    /// Used when the load resistance is higher than the source resistance.
    /// </summary>
    AtLoad,

    /// <summary>
    /// The series element is at the load, the shunt element is across the source.
    /// Used when the load resistance is lower than the source resistance.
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
/// There are usually two solutions, one with each sign of the square root. The formulas follow
/// Pozar, Microwave Engineering, chapter 5.1. A pure reactance (R = 0) cannot be matched,
/// because it takes no power.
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

        List<LMatchingSolution> solutions = loadResistanceOhm > sourceResistanceOhm
            ? DesignWithShuntAtLoad(loadResistanceOhm, loadReactanceOhm, sourceResistanceOhm)
            : DesignWithShuntAtSource(loadResistanceOhm, loadReactanceOhm, sourceResistanceOhm);

        // If R already matches, both signs give the same solution: only the reactance is compensated.
        if (solutions.Count == 2 && IsSame(solutions[0], solutions[1]))
        {
            solutions.RemoveAt(1);
        }

        return solutions;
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
    /// R_L > Z₀: the shunt element first lowers the resistance to Z₀, then the series element
    /// cancels the remaining reactance.
    /// </summary>
    private static List<LMatchingSolution> DesignWithShuntAtLoad(double resistance, double reactance, double source)
    {
        double magnitudeSquared = resistance * resistance + reactance * reactance;
        double root = Math.Sqrt(resistance / source) * Math.Sqrt(magnitudeSquared - source * resistance);

        var solutions = new List<LMatchingSolution>();

        foreach (double sign in new[] { 1.0, -1.0 })
        {
            double susceptance = (reactance + sign * root) / magnitudeSquared;
            double seriesReactance = 1 / susceptance + reactance * source / resistance - source / (susceptance * resistance);

            solutions.Add(new LMatchingSolution(ShuntPosition.AtLoad, seriesReactance, susceptance));
        }

        return solutions;
    }

    /// <summary>
    /// R_L ≤ Z₀: the series element and the shunt element together raise the resistance to Z₀.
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

    private static bool IsSame(LMatchingSolution first, LMatchingSolution second)
    {
        return first.SeriesReactanceOhm == second.SeriesReactanceOhm
            && first.ShuntSusceptanceSiemens == second.ShuntSusceptanceSiemens;
    }
}
