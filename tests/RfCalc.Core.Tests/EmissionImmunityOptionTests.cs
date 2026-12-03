using RfCalc.Core;

namespace RfCalc.Core.Tests;

/// <summary>
/// The options of the emission and immunity calculators: the loss in front of the receiver,
/// the antenna mismatch and the average power of the conducted immunity test.
/// </summary>
public class EmissionImmunityOptionTests
{
    [Fact]
    public void ALossInFrontAddsToTheNoiseFigure()
    {
        // A 3 dB cable in front of a 10 dB receiver: F = 2 · 10 = 20, so 13 dB.
        Assert.Equal(13, ThermalNoise.WithInputLossDb(10, 3), 1e-12);
    }

    [Fact]
    public void ALossInFrontOfAPreamplifierCostsMoreThanBehindIt()
    {
        // Preamplifier 3 dB / 20 dB, receiver 10 dB. Behind the preamplifier, a 3 dB loss only adds 0.13 dB.
        double withLossInFront = ThermalNoise.WithInputLossDb(ThermalNoise.CascadeNoiseFigureDb(3, 20, 10), 3);
        double withLossBehind = ThermalNoise.CascadeNoiseFigureDb(3, 20 - 3, 10);

        Assert.True(withLossInFront > withLossBehind + 2.5);
    }

    [Fact]
    public void AnAntennaWithVswr2NeedsAnEighthMorePower()
    {
        // |Γ| = 1/3, so the antenna takes 8/9 of the forward power: 0.51 dB more.
        var matched = RadiatedImmunityPower.ForTestLevel(10, 0.8, 0, 6, 3, 0);
        var mismatched = RadiatedImmunityPower.ForTestLevel(10, 0.8, 0, 6, 3, 0, antennaVswr: 2);

        Assert.Equal(9.0 / 8, mismatched.CarrierPowerWatt / matched.CarrierPowerWatt, 1e-12);
        Assert.Equal(0.5115, mismatched.AntennaMismatchLossDb, 1e-4);
        Assert.Equal(0, matched.AntennaMismatchLossDb, 1e-12);
    }

    [Fact]
    public void TheConductedTestHasTheAveragePowerOfTheAm()
    {
        // 10 V with 6 dB: about 2 W carrier, and 1 + 0.8² / 2 = 1.32 times that on average.
        var power = ConductedImmunityPower.ForTestLevel(10, 0.8, 6, 0);

        Assert.Equal(1.32 * power.CarrierPowerWatt, power.AveragePowerWatt, 1e-12);
    }
}
