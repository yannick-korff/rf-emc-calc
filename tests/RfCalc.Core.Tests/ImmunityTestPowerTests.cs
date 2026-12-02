using RfCalc.Core;

namespace RfCalc.Core.Tests;

public class ImmunityTestPowerTests
{
    [Fact]
    public void TenVoltPerMeterAtThreeMeterWithSixDbiNeedAboutSevenPointFiveWattCarrier()
    {
        // P = (E · d)² / (30 · G) = (10 · 3)² / (30 · 3.981) = 7.536 W
        var power = ImmunityTestPower.ForTestLevel(10, 0.8, 0, 6, 3, 0);

        Assert.Equal(7.536, power.CarrierPowerWatt, 1e-3);
    }

    [Fact]
    public void EightyPercentAmMultipliesTheCarrierPowerByTheKnownFactors()
    {
        var power = ImmunityTestPower.ForTestLevel(10, 0.8, 0, 6, 3, 0);

        Assert.Equal(3.24, power.PeakEnvelopePowerWatt / power.CarrierPowerWatt, 1e-12);
        Assert.Equal(1.32, power.AveragePowerWatt / power.CarrierPowerWatt, 1e-12);
        Assert.Equal(18, power.PeakFieldVoltPerMeter, 1e-12);
    }

    [Fact]
    public void TheMarginAndTheCableLossAreAddedInDecibel()
    {
        var withoutLosses = ImmunityTestPower.ForTestLevel(10, 0.8, 0, 6, 3, 0);
        var withLosses = ImmunityTestPower.ForTestLevel(10, 0.8, 2, 6, 3, 3);

        double carrierRatioDb = Decibel.FromPowerRatio(withLosses.CarrierPowerWatt / withoutLosses.CarrierPowerWatt);
        double requiredRatioDb = Decibel.FromPowerRatio(withLosses.RequiredAmplifierPowerWatt / withoutLosses.PeakEnvelopePowerWatt);

        Assert.Equal(2, carrierRatioDb, 1e-9);
        Assert.Equal(5, requiredRatioDb, 1e-9);
    }

    [Fact]
    public void WithoutModulationAllPowersAreTheCarrierPower()
    {
        var power = ImmunityTestPower.ForTestLevel(3, 0, 1, 0, 1, 0);

        Assert.Equal(power.CarrierPowerWatt, power.PeakEnvelopePowerWatt, 1e-12);
        Assert.Equal(power.CarrierPowerWatt, power.AveragePowerWatt, 1e-12);
        Assert.Equal(power.CarrierPowerWatt, power.RequiredAmplifierPowerWatt, 1e-12);
    }

    [Theory]
    [InlineData(1.1)]
    [InlineData(-0.1)]
    public void InvalidModulationDepthsAreRejected(double modulationDepth)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ImmunityTestPower.ForTestLevel(10, modulationDepth, 0, 6, 3, 0));
    }
}
