using RfCalc.Core;

namespace RfCalc.Core.Tests;

public class ImmunityPowerTests
{
    // ---------- Radiated immunity ----------

    [Fact]
    public void TenVoltPerMeterAtThreeMeterWithSixDbiNeedAboutSevenPointFiveWattCarrier()
    {
        // P = (E · d)² / (30 · G) = (10 · 3)² / (30 · 3.981) = 7.536 W
        var power = RadiatedImmunityPower.ForTestLevel(10, 0.8, 0, 6, 3, 0);

        Assert.Equal(7.536, power.CarrierPowerWatt, 1e-3);
    }

    [Fact]
    public void EightyPercentAmMultipliesTheCarrierPowerByTheKnownFactors()
    {
        var power = RadiatedImmunityPower.ForTestLevel(10, 0.8, 0, 6, 3, 0);

        Assert.Equal(3.24, power.PeakEnvelopePowerWatt / power.CarrierPowerWatt, 1e-12);
        Assert.Equal(1.32, power.AveragePowerWatt / power.CarrierPowerWatt, 1e-12);
        Assert.Equal(18, power.PeakFieldVoltPerMeter, 1e-12);
    }

    [Fact]
    public void TheMarginAndTheCableLossAreAddedInDecibel()
    {
        var withoutLosses = RadiatedImmunityPower.ForTestLevel(10, 0.8, 0, 6, 3, 0);
        var withLosses = RadiatedImmunityPower.ForTestLevel(10, 0.8, 2, 6, 3, 3);

        double carrierRatioDb = Decibel.FromPowerRatio(withLosses.CarrierPowerWatt / withoutLosses.CarrierPowerWatt);
        double requiredRatioDb = Decibel.FromPowerRatio(withLosses.RequiredAmplifierPowerWatt / withoutLosses.PeakEnvelopePowerWatt);

        Assert.Equal(2, carrierRatioDb, 1e-9);
        Assert.Equal(5, requiredRatioDb, 1e-9);
    }

    [Fact]
    public void WithoutModulationAllPowersAreTheCarrierPower()
    {
        var power = RadiatedImmunityPower.ForTestLevel(3, 0, 1, 0, 1, 0);

        Assert.Equal(power.CarrierPowerWatt, power.PeakEnvelopePowerWatt, 1e-12);
        Assert.Equal(power.CarrierPowerWatt, power.AveragePowerWatt, 1e-12);
        Assert.Equal(power.CarrierPowerWatt, power.RequiredAmplifierPowerWatt, 1e-12);
    }

    [Theory]
    [InlineData(1.1)]
    [InlineData(-0.1)]
    public void InvalidModulationDepthsAreRejected(double modulationDepth)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => RadiatedImmunityPower.ForTestLevel(10, modulationDepth, 0, 6, 3, 0));
    }

    // ---------- Conducted immunity ----------

    [Fact]
    public void TenVoltWithASixDecibelAttenuatorNeedsAboutTwoWattCarrier()
    {
        var power = ConductedImmunityPower.ForTestLevel(10, 0.8, 6, 0);

        // (10 V / 2)² / 50 Ω = 0.5 W behind the attenuator, times 3.98 for 6 dB
        Assert.Equal(1.9905, power.CarrierPowerWatt, 1e-4);
        Assert.Equal(6.4493, power.PeakEnvelopePowerWatt, 1e-4);
        Assert.Equal(10.0 / 6, power.CalibrationVoltageVolt, 1e-12);
    }

    [Theory]
    [InlineData(150, 5, 0.033333)]
    [InlineData(50, 2.5, 0.05)]
    [InlineData(0, 0, 0.066667)]
    public void ALowerEutImpedanceGetsLessVoltageButMoreCurrent(double eutImpedanceOhm, double expectedVolt, double expectedAmpere)
    {
        Assert.Equal(expectedVolt, ConductedImmunityPower.EutVoltageVolt(10, eutImpedanceOhm), 1e-9);
        Assert.Equal(expectedAmpere, ConductedImmunityPower.EutCurrentAmpere(10, eutImpedanceOhm), 1e-6);
    }

    [Fact]
    public void TheEutGetsTheMostPowerWhenItMatchesTheSource()
    {
        double matched = ConductedImmunityPower.EutPowerWatt(10, 150);

        Assert.Equal(1.0 / 6, matched, 1e-9);
        Assert.True(ConductedImmunityPower.EutPowerWatt(10, 50) < matched);
        Assert.True(ConductedImmunityPower.EutPowerWatt(10, 500) < matched);
    }

    [Fact]
    public void TheMarginIsAddedToThePeakEnvelopePower()
    {
        var power = ConductedImmunityPower.ForTestLevel(3, 0.8, 6, 3);

        Assert.Equal(3, Decibel.FromPowerRatio(power.RequiredAmplifierPowerWatt / power.PeakEnvelopePowerWatt), 1e-9);
    }
}
