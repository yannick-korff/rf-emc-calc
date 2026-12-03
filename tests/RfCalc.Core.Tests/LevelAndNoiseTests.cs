using RfCalc.Core;

namespace RfCalc.Core.Tests;

public class LevelAndNoiseTests
{
    // ---------- Level sum ----------

    [Fact]
    public void TwoEqualUncorrelatedLevelsAddUpTo3DecibelMore()
    {
        Assert.Equal(3.0103, LevelSum.UncorrelatedDb(0, 0), 1e-4);
        Assert.Equal(43.0103, LevelSum.UncorrelatedDb(40, 40), 1e-4);
    }

    [Fact]
    public void ASignal10DecibelLowerAddsOnly0Point41Decibel()
    {
        Assert.Equal(0.4139, LevelSum.UncorrelatedDb(0, -10), 1e-4);
    }

    [Fact]
    public void TwoEqualCoherentLevelsInPhaseAddUpTo6DecibelMore()
    {
        Assert.Equal(6.0206, LevelSum.InPhaseDb(0, 0), 1e-4);
    }

    [Fact]
    public void HugeLevelsDoNotOverflow()
    {
        // 10^(4000/10) and 10^(7000/20) do not fit into a double, so a direct sum would give infinity.
        Assert.Equal(4003.0103, LevelSum.UncorrelatedDb(4000, 4000), 1e-4);
        Assert.Equal(7006.0206, LevelSum.InPhaseDb(7000, 7000), 1e-4);
        Assert.Equal(7000 - 6.0206, LevelSum.AntiphaseDb(7000, 7000 - 6.0206), 1e-3);
    }

    [Fact]
    public void AReadingThatOnlyDiffersByRoundingCannotBeSubtracted()
    {
        // 1e-16 dB above the noise leaves a signal power of 1 − 10^(−1e-17) = 0 in a double.
        Assert.False(LevelSum.CanSubtract(1e-16, 0));
        Assert.True(LevelSum.CanSubtract(1e-6, 0));
    }

    [Fact]
    public void TwoEqualLevelsInAntiphaseCancel()
    {
        Assert.Equal(double.NegativeInfinity, LevelSum.AntiphaseDb(20, 20));
    }

    [Fact]
    public void AHalfAmplitudeInAntiphaseLeavesTheOtherHalf()
    {
        // 0 dB and −6.02 dB are the amplitudes 1 and 0.5. In phase they give 1.5, in antiphase 0.5.
        double halfDb = -6.0206;

        Assert.Equal(3.5218, LevelSum.InPhaseDb(0, halfDb), 1e-3);
        Assert.Equal(-6.0206, LevelSum.AntiphaseDb(0, halfDb), 1e-3);
        Assert.Equal(LevelSum.AntiphaseDb(0, halfDb), LevelSum.AntiphaseDb(halfDb, 0));
    }

    [Theory]
    [InlineData(10, 0.4576)]
    [InlineData(6, 1.2563)]
    [InlineData(3, 3.0206)]
    public void TheNoiseCorrectionGrowsWhenTheReadingIsCloseToTheNoise(double distanceToNoiseDb, double expectedCorrectionDb)
    {
        double signalDb = LevelSum.SubtractUncorrelatedDb(distanceToNoiseDb, 0);

        Assert.Equal(expectedCorrectionDb, distanceToNoiseDb - signalDb, 1e-4);
    }

    [Fact]
    public void AReadingAtTheNoiseLevelCannotBeCorrected()
    {
        Assert.False(LevelSum.CanSubtract(0, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => LevelSum.SubtractUncorrelatedDb(-1, 0));
    }

    // ---------- Thermal noise ----------

    [Fact]
    public void TheNoiseDensityAt290KelvinIsAbout174DecibelMilliwattPerHertz()
    {
        Assert.Equal(-173.98, ThermalNoise.DensityDbmPerHz, 1e-2);
    }

    [Theory]
    [InlineData(200, -150.965)]
    [InlineData(9e3, -134.433)]
    [InlineData(120e3, -123.183)]
    [InlineData(1e6, -113.975)]
    public void TheThermalNoiseInTheCisprBandwidths(double bandwidthHz, double expectedDbm)
    {
        Assert.Equal(expectedDbm, ThermalNoise.PowerDbm(bandwidthHz), 1e-3);
    }

    [Fact]
    public void TheNoiseFigureRaisesTheFloorByTheSameAmount()
    {
        Assert.Equal(ThermalNoise.PowerDbm(9e3) + 10, ThermalNoise.NoiseFloorDbm(9e3, 10), 1e-12);
    }

    [Fact]
    public void ANoiseFigureOf3DecibelIsAbout290Kelvin()
    {
        Assert.Equal(288.6, ThermalNoise.NoiseTemperatureKelvin(3), 1e-1);
    }

    [Fact]
    public void APreamplifierHidesTheNoiseOfTheReceiver()
    {
        // F = 1.995 + (10 − 1) / 100 = 2.085, which is 3.19 dB
        Assert.Equal(3.19, ThermalNoise.CascadeNoiseFigureDb(3, 20, 10), 1e-2);
    }
}
