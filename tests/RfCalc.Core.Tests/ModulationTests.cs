using RfCalc.Core;

namespace RfCalc.Core.Tests;

public class ModulationTests
{
    [Fact]
    public void TheCrestFactorOfASineIsTheSquareRootOfTwo()
    {
        Assert.Equal(1.414214, SineWave.PeakFromRms(1), 1e-6);
        Assert.Equal(1, SineWave.RmsFromPeak(Math.Sqrt(2)), 1e-12);
    }

    [Fact]
    public void EightyPercentAmIncreasesThePeakAmplitudeBy1Point8()
    {
        Assert.Equal(1.8, AmplitudeModulation.PeakAmplitudeFactor(0.8), 1e-12);
    }

    [Fact]
    public void EightyPercentAmIncreasesThePeakEnvelopePowerBy3Point24()
    {
        Assert.Equal(3.24, AmplitudeModulation.PeakEnvelopePowerFactor(0.8), 1e-12);
    }

    [Fact]
    public void EightyPercentAmIncreasesTheAveragePowerBy1Point32()
    {
        Assert.Equal(1.32, AmplitudeModulation.AveragePowerFactor(0.8), 1e-12);
        Assert.Equal(Math.Sqrt(1.32), AmplitudeModulation.RmsFactor(0.8), 1e-12);
    }

    [Fact]
    public void WithoutModulationAllFactorsAreOne()
    {
        Assert.Equal(1, AmplitudeModulation.PeakAmplitudeFactor(0), 1e-12);
        Assert.Equal(1, AmplitudeModulation.PeakEnvelopePowerFactor(0), 1e-12);
        Assert.Equal(1, AmplitudeModulation.AveragePowerFactor(0), 1e-12);
    }

    [Fact]
    public void HundredPercentAmQuadruplesThePeakEnvelopePower()
    {
        Assert.Equal(4, AmplitudeModulation.PeakEnvelopePowerFactor(1), 1e-12);
        Assert.Equal(1.5, AmplitudeModulation.AveragePowerFactor(1), 1e-12);
    }

    [Fact]
    public void AnUnmodulatedCarrierOf0DecibelMilliwattAt50OhmHasAPeakOf316Millivolt()
    {
        double carrierVolts = LevelConverter.ToVolts(0, LevelUnit.DecibelMilliwatt, 50);

        var carrier = ModulatedCarrier.FromCarrierVoltage(carrierVolts, impedanceOhm: 50, modulationDepth: 0);

        Assert.Equal(0.316228, carrier.PeakVoltageVolt, 1e-6);
        Assert.Equal(6.32456e-3, carrier.PeakCurrentAmpere, 1e-8);
        Assert.Equal(1e-3, carrier.PeakEnvelopePowerWatt, 1e-12);
        Assert.Equal(carrier.CarrierPowerWatt, carrier.AveragePowerWatt, 1e-12);
    }

    [Fact]
    public void WithEightyPercentAmThePeakRisesBy1Point8AndThePepBy3Point24()
    {
        var carrier = ModulatedCarrier.FromCarrierVoltage(carrierVoltageVolt: 1, impedanceOhm: 50, modulationDepth: 0.8);

        Assert.Equal(Math.Sqrt(2) * 1.8, carrier.PeakVoltageVolt, 1e-12);
        Assert.Equal(carrier.CarrierPowerWatt * 3.24, carrier.PeakEnvelopePowerWatt, 1e-12);
        Assert.Equal(carrier.CarrierPowerWatt * 1.32, carrier.AveragePowerWatt, 1e-12);
        Assert.Equal(Math.Sqrt(1.32), carrier.RmsVoltageVolt, 1e-12);
    }

    [Theory]
    [InlineData(-0.1)]
    [InlineData(1.2)]
    [InlineData(double.NaN)]
    public void ModulationDepthsOutsideZeroToOneAreRejected(double depth)
    {
        Assert.False(AmplitudeModulation.IsValidDepth(depth));
        Assert.Throws<ArgumentOutOfRangeException>(() => AmplitudeModulation.PeakAmplitudeFactor(depth));
    }
}
