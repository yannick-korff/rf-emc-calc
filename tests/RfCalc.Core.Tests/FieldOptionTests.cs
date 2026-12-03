using RfCalc.Core;

namespace RfCalc.Core.Tests;

/// <summary>
/// The options of the field calculators: the ground plane, the field regions with the antenna size
/// and independent reference values for the field and the antenna factor.
/// </summary>
public class FieldOptionTests
{
    [Fact]
    public void AGroundPlaneDoublesTheFieldAtMost()
    {
        TransmitChain freeSpace = TransmitChain.FromTransmitPower(10, 0, 6, 3);
        TransmitChain overGround = TransmitChain.FromTransmitPower(10, 0, 6, 3, isOverGroundPlane: true);

        Assert.Equal(2 * freeSpace.ElectricFieldVoltPerMeter, overGround.ElectricFieldVoltPerMeter, 1e-9);
        Assert.Equal(2 * freeSpace.MagneticFieldAmperePerMeter, overGround.MagneticFieldAmperePerMeter, 1e-12);
        Assert.Equal(4 * freeSpace.PowerDensityWattPerSquareMeter, overGround.PowerDensityWattPerSquareMeter, 1e-9);
        Assert.Equal(freeSpace.EirpWatt, overGround.EirpWatt, 1e-12);
    }

    [Fact]
    public void AGroundPlaneNeedsAQuarterOfThePowerForTheSameField()
    {
        TransmitChain freeSpace = TransmitChain.ForTargetField(10, 0, 6, 3);
        TransmitChain overGround = TransmitChain.ForTargetField(10, 0, 6, 3, isOverGroundPlane: true);

        Assert.Equal(freeSpace.TransmitPowerWatt / 4, overGround.TransmitPowerWatt, 1e-9);
        Assert.Equal(10, overGround.ElectricFieldVoltPerMeter, 1e-9);
    }

    [Fact]
    public void OneWattErpGivesSevenVoltPerMeterAtOneMeter()
    {
        // The rule E = 7.0 · √ERP / d checks the constant 30 and the dipole gain of 2.15 dBi together.
        TransmitChain chain = TransmitChain.FromTransmitPower(1, 0, AntennaGain.DipoleGainDbi, 1);

        Assert.Equal(7.0, chain.ElectricFieldVoltPerMeter, 0.05);
        Assert.Equal(1, chain.ErpWatt, 1e-12);
    }

    [Fact]
    public void AHalfWaveDipoleAt100MegahertzHasAnAntennaFactorOf8Decibel()
    {
        // 20·lg(100) − 2.15 − 29.77 = 8.08 dB/m.
        Assert.Equal(8.08, AntennaFactor.FromGainDbi(100e6, AntennaGain.DipoleGainDbi, 50), 1e-2);
    }

    [Theory]
    [InlineData(0.1, FieldRegion.ReactiveNearField)]
    [InlineData(0.5, FieldRegion.Transition)]
    [InlineData(1.0, FieldRegion.FarField)]     // exactly at λ, the far field starts
    [InlineData(5.0, FieldRegion.FarField)]
    public void ASmallAntennaHasATransitionRegionUpToTheWavelength(double distanceMeter, FieldRegion expected)
    {
        // 299.79 MHz gives λ = 1 m and λ/2π = 0.159 m.
        Assert.Equal(expected, FarField.GetFieldRegion(distanceMeter, 299.792458e6, antennaSizeMeter: 0.1));
        Assert.Equal(expected, FarField.GetFieldRegion(distanceMeter, 299.792458e6));
    }

    [Theory]
    [InlineData(1.0, FieldRegion.ReactiveNearField)]   // below 0.62 · √(8) = 1.75 m
    [InlineData(3.0, FieldRegion.RadiatingNearField)]
    [InlineData(10.0, FieldRegion.FarField)]           // beyond 2 · 2² / 1 = 8 m
    public void ALargeAntennaHasARadiatingNearFieldUpToTheFraunhoferDistance(double distanceMeter, FieldRegion expected)
    {
        Assert.Equal(expected, FarField.GetFieldRegion(distanceMeter, 299.792458e6, antennaSizeMeter: 2));
    }

    [Theory]
    [InlineData(0.40, false)]
    [InlineData(0.41, true)]
    public void TheLargeAntennaLimitOfTheReactiveNearFieldDecidesAbove0Point4Wavelengths(double sizeInWavelengths, bool isLargeLimitDeciding)
    {
        double limit = FarField.ReactiveNearFieldLimitMeter(sizeInWavelengths, 1);

        Assert.Equal(isLargeLimitDeciding, limit > 1 / (2 * Math.PI));
    }

    [Theory]
    [InlineData(0.70, false)]
    [InlineData(0.71, true)]
    public void TheFraunhoferDistanceDecidesAbove0Point71Wavelengths(double sizeInWavelengths, bool isFraunhoferDeciding)
    {
        Assert.Equal(isFraunhoferDeciding, FarField.FarFieldStartDistanceMeter(sizeInWavelengths, 1) > 1);
    }
}
