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
}
