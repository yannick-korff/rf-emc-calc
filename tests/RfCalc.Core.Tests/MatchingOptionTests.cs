using RfCalc.Core;

namespace RfCalc.Core.Tests;

/// <summary>
/// The options of the matching calculators: the mismatch uncertainty and the Q of an L network.
/// </summary>
public class MatchingOptionTests
{
    [Fact]
    public void Vswr1Point5AndVswr2GiveTheKnownUncertainty()
    {
        // |Γ| = 0.2 and 1/3, so the product is p = 0.0667. The power at the load is 1 / |1 − Γ₁·Γ₂|² times
        // the power with a matched source: at most −20·lg(1 − p) = +0.60 dB, at least −20·lg(1 + p) = −0.56 dB.
        (double lowDb, double highDb) = ReflectionCoefficient.MismatchUncertaintyDb(
            ReflectionCoefficient.FromVswr(1.5), ReflectionCoefficient.FromVswr(2));

        Assert.Equal(0.599, highDb, 1e-3);
        Assert.Equal(-0.561, lowDb, 1e-3);
    }

    [Fact]
    public void TheUncertaintyLimitsAreTheExtremesOverThePhase()
    {
        // The limits must enclose −20·lg|1 − Γ₁·Γ₂| for every phase between the two reflections.
        (double lowDb, double highDb) = ReflectionCoefficient.MismatchUncertaintyDb(
            ReflectionCoefficient.FromMagnitude(0.9), ReflectionCoefficient.FromMagnitude(0.9));

        double highestDb = double.NegativeInfinity;
        double lowestDb = double.PositiveInfinity;

        for (int step = 0; step < 3600; step++)
        {
            var product = System.Numerics.Complex.FromPolarCoordinates(0.81, step * Math.PI / 1800);
            double levelDb = -20 * Math.Log10((1 - product).Magnitude);
            highestDb = Math.Max(highestDb, levelDb);
            lowestDb = Math.Min(lowestDb, levelDb);
        }

        Assert.Equal(highestDb, highDb, 1e-6);
        Assert.Equal(lowestDb, lowDb, 1e-6);
    }

    [Fact]
    public void TheQOfTheDefaultLoadDependsOnTheArrangement()
    {
        // 12 − j30 Ω on 50 Ω: the node of a shunt at the load has Q = 0.860, the node of a series element at the load 1.780.
        IReadOnlyList<LMatchingSolution> solutions = LMatchingNetwork.Design(12, -30, 50);

        Assert.Equal(0.860, LMatchingNetwork.NodeQualityFactor(solutions[0], 12, -30), 1e-3);
        Assert.Equal(1.780, LMatchingNetwork.NodeQualityFactor(solutions[2], 12, -30), 1e-3);
    }

    [Theory]
    [InlineData(10, -20, 2)]
    [InlineData(5, -15, 3)]    // here the formula for X leaves a rounding residue of about 3e-14 Ω
    public void ASingleElementShowsTheQOfTheLoad(double resistance, double reactance, double expectedQ)
    {
        // These loads have G = 1/50 S, so a shunt inductor alone matches them. The bandwidth is set by the load.
        LMatchingSolution solution = Assert.Single(LMatchingNetwork.Design(resistance, reactance, 50), solution => solution.SeriesReactanceOhm == 0);

        Assert.Equal(expectedQ, LMatchingNetwork.NodeQualityFactor(solution, resistance, reactance), 1e-6);
    }

    [Fact]
    public void AMatchedPortGivesNoUncertainty()
    {
        (double lowDb, double highDb) = ReflectionCoefficient.MismatchUncertaintyDb(
            ReflectionCoefficient.FromVswr(1), ReflectionCoefficient.FromVswr(3));

        Assert.Equal(0, lowDb, 1e-12);
        Assert.Equal(0, highDb, 1e-12);
    }

    [Theory]
    [InlineData(200, 50, 1.7321)]   // √(200 / 50 − 1) = √3
    [InlineData(10, 50, 2)]         // √(50 / 10 − 1) = 2
    public void TheQOfAResistiveLoadFollowsFromTheResistanceRatio(double loadOhm, double sourceOhm, double expectedQ)
    {
        foreach (LMatchingSolution solution in LMatchingNetwork.Design(loadOhm, 0, sourceOhm))
        {
            Assert.Equal(expectedQ, LMatchingNetwork.NodeQualityFactor(solution, loadOhm, 0), 1e-4);
        }
    }
}
