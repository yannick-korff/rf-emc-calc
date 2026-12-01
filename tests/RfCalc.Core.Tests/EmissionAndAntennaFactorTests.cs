using RfCalc.Core;

namespace RfCalc.Core.Tests;

public class EmissionAndAntennaFactorTests
{
    [Fact]
    public void ReadingPlusAntennaFactorAndCableLossMinusPreampGivesTheFieldStrength()
    {
        // 40 dBµV + 15 dB/m + 2 dB + 0 dB − 20 dB = 37 dBµV/m
        double field = EmissionMeasurement.FieldStrengthDbuVpm(
            readingDbuV: 40, antennaFactorDbPerMeter: 15, cableLossDb: 2, attenuatorDb: 0, preampGainDb: 20);

        Assert.Equal(37, field, 1e-12);
    }

    [Fact]
    public void AnAttenuatorInFrontOfTheReceiverIsAddedLikeACableLoss()
    {
        double withoutAttenuator = EmissionMeasurement.FieldStrengthDbuVpm(40, 15, 2, 0, 0);
        double withAttenuator = EmissionMeasurement.FieldStrengthDbuVpm(40, 15, 2, 10, 0);

        Assert.Equal(withoutAttenuator + 10, withAttenuator, 1e-12);
    }

    [Fact]
    public void AnIsotropicAntennaAt100MegahertzAnd50OhmHasAnAntennaFactorOfAbout10Point23()
    {
        Assert.Equal(10.23, AntennaFactor.FromGainDbi(100e6, gainDbi: 0, impedanceOhm: 50), 0.01);
    }

    [Theory]
    [InlineData(30)]
    [InlineData(300)]
    [InlineData(1000)]
    [InlineData(6000)]
    public void At50OhmTheAntennaFactorMatchesTheRuleOfThumb(double frequencyMhz)
    {
        // AF [dB/m] = 20·lg(f / MHz) − G [dBi] − 29.77
        double expected = 20 * Math.Log10(frequencyMhz) - 6 - 29.77;

        Assert.Equal(expected, AntennaFactor.FromGainDbi(frequencyMhz * 1e6, gainDbi: 6, impedanceOhm: 50), 0.01);
    }

    [Fact]
    public void GainAndAntennaFactorConvertBackToTheSameGain()
    {
        double antennaFactor = AntennaFactor.FromGainDbi(450e6, gainDbi: 7.3, impedanceOhm: 50);

        Assert.Equal(7.3, AntennaFactor.ToGainDbi(450e6, antennaFactor, impedanceOhm: 50), 1e-9);
    }

    [Fact]
    public void At75OhmTheAntennaFactorIsAbout1Point76DecibelLowerThanAt50Ohm()
    {
        double at50Ohm = AntennaFactor.FromGainDbi(100e6, 0, 50);
        double at75Ohm = AntennaFactor.FromGainDbi(100e6, 0, 75);

        // 10·lg(75 / 50) = 1.76 dB
        Assert.Equal(1.76, at50Ohm - at75Ohm, 0.01);
    }
}
