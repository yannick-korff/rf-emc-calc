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
        // |Γ| = 0.2 and 1/3, so the product is 0.0667: 20·lg(1.0667) = +0.56 dB and 20·lg(0.9333) = −0.60 dB.
        (double lowDb, double highDb) = ReflectionCoefficient.MismatchUncertaintyDb(
            ReflectionCoefficient.FromVswr(1.5), ReflectionCoefficient.FromVswr(2));

        Assert.Equal(0.561, highDb, 1e-3);
        Assert.Equal(-0.599, lowDb, 1e-3);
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
