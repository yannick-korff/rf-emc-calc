using RfCalc.Core;

namespace RfCalc.Core.Tests;

public class ReflectionCoefficientTests
{
    [Fact]
    public void AVswrOf2IsAReturnLossOfAbout9Point54Decibel()
    {
        var reflection = ReflectionCoefficient.FromVswr(2);

        Assert.Equal(1.0 / 3.0, reflection.Magnitude, 1e-12);
        Assert.Equal(9.5424, reflection.ReturnLossDb, 1e-4);
        Assert.Equal(1.0 / 9.0, reflection.ReflectedPowerFraction, 1e-12);
        Assert.Equal(0.5115, reflection.MismatchLossDb, 1e-4);
    }

    [Fact]
    public void AReturnLossOf20DecibelIsAVswrOfAbout1Point22()
    {
        var reflection = ReflectionCoefficient.FromReturnLoss(20);

        Assert.Equal(0.1, reflection.Magnitude, 1e-12);
        Assert.Equal(1.2222, reflection.Vswr, 1e-4);
        Assert.Equal(0.0436, reflection.MismatchLossDb, 1e-4);
    }

    [Theory]
    [InlineData(0.05)]
    [InlineData(0.5)]
    [InlineData(0.9)]
    public void AllThreeWaysGiveTheSameReflectionCoefficient(double magnitude)
    {
        var fromMagnitude = ReflectionCoefficient.FromMagnitude(magnitude);
        var fromVswr = ReflectionCoefficient.FromVswr(fromMagnitude.Vswr);
        var fromReturnLoss = ReflectionCoefficient.FromReturnLoss(fromMagnitude.ReturnLossDb);

        Assert.Equal(magnitude, fromVswr.Magnitude, 1e-12);
        Assert.Equal(magnitude, fromReturnLoss.Magnitude, 1e-12);
    }

    [Fact]
    public void APerfectMatchHasAVswrOf1AndAnInfiniteReturnLoss()
    {
        var reflection = ReflectionCoefficient.FromMagnitude(0);

        Assert.Equal(1, reflection.Vswr, 1e-12);
        Assert.True(double.IsPositiveInfinity(reflection.ReturnLossDb));
        Assert.Equal(0, reflection.MismatchLossDb, 1e-12);
    }

    [Fact]
    public void TotalReflectionHasAnInfiniteVswrAndMismatchLoss()
    {
        var reflection = ReflectionCoefficient.FromMagnitude(1);

        Assert.True(double.IsPositiveInfinity(reflection.Vswr));
        Assert.True(double.IsPositiveInfinity(reflection.MismatchLossDb));
        Assert.Equal(0, reflection.ReturnLossDb, 1e-12);
    }

    [Theory]
    [InlineData(0.99)]
    [InlineData(double.NaN)]
    public void VswrBelowOneIsRejected(double vswr)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ReflectionCoefficient.FromVswr(vswr));
    }

    [Theory]
    [InlineData(-0.1)]
    [InlineData(1.1)]
    public void MagnitudesOutsideZeroToOneAreRejected(double magnitude)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ReflectionCoefficient.FromMagnitude(magnitude));
    }

    [Fact]
    public void NegativeReturnLossIsRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ReflectionCoefficient.FromReturnLoss(-1));
    }

    // ---------- Load impedance ----------

    [Theory]
    [InlineData(75, 1.5)]
    [InlineData(100, 2)]
    [InlineData(25, 2)]
    public void AResistiveLoadHasAVswrOfTheGreaterResistanceDividedByTheSmaller(double loadResistanceOhm, double expectedVswr)
    {
        var reflection = ReflectionCoefficient.FromLoadImpedance(loadResistanceOhm, 0, 50);

        Assert.Equal(expectedVswr, reflection.Vswr, 1e-12);
    }

    [Fact]
    public void ALoadEqualToTheLineImpedanceIsAPerfectMatch()
    {
        var reflection = ReflectionCoefficient.FromLoadImpedance(50, 0, 50);

        Assert.Equal(0, reflection.Magnitude, 1e-12);
    }

    [Theory]
    [InlineData(25)]
    [InlineData(-25)]
    public void AReactanceCausesAMismatchEvenWithTheRightResistance(double loadReactanceOhm)
    {
        var reflection = ReflectionCoefficient.FromLoadImpedance(50, loadReactanceOhm, 50);

        // |Γ| = |j25 / (100 + j25)| = 25 / √(100² + 25²)
        Assert.Equal(0.24254, reflection.Magnitude, 1e-5);
        Assert.Equal(1.6404, reflection.Vswr, 1e-4);
        Assert.Equal(12.3045, reflection.ReturnLossDb, 1e-4);
    }

    [Fact]
    public void AnInductiveLoadLiesInTheUpperHalfOfTheSmithChart()
    {
        // Γ = j25 / (100 + j25) = (625 + j2500) / 10625
        var inductive = ReflectionCoefficient.ComplexFromLoadImpedance(50, 25, 50);
        var capacitive = ReflectionCoefficient.ComplexFromLoadImpedance(50, -25, 50);

        Assert.Equal(0.05882, inductive.Real, 1e-5);
        Assert.Equal(0.23529, inductive.Imaginary, 1e-5);
        Assert.Equal(-0.23529, capacitive.Imaginary, 1e-5);
    }

    [Fact]
    public void AShortLiesAtTheLeftEndOfTheSmithChart()
    {
        var shortCircuit = ReflectionCoefficient.ComplexFromLoadImpedance(0, 0, 50);

        Assert.Equal(-1, shortCircuit.Real, 1e-12);
        Assert.Equal(0, shortCircuit.Imaginary, 1e-12);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(0, 30)]
    [InlineData(0, -1e6)]
    public void APureReactanceOrAShortReflectsEverything(double loadResistanceOhm, double loadReactanceOhm)
    {
        var reflection = ReflectionCoefficient.FromLoadImpedance(loadResistanceOhm, loadReactanceOhm, 50);

        Assert.Equal(1, reflection.Magnitude, 1e-12);
        Assert.True(double.IsPositiveInfinity(reflection.Vswr));
    }

    [Theory]
    [InlineData(-1, 0, 50)]
    [InlineData(50, double.NaN, 50)]
    [InlineData(50, 0, 0)]
    [InlineData(1e308, 1e308, 50)]
    public void InvalidImpedancesAreRejected(double loadResistanceOhm, double loadReactanceOhm, double lineImpedanceOhm)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => ReflectionCoefficient.FromLoadImpedance(loadResistanceOhm, loadReactanceOhm, lineImpedanceOhm));
    }
}
