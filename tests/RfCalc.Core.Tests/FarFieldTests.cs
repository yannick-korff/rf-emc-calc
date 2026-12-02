using RfCalc.Core;

namespace RfCalc.Core.Tests;

public class FarFieldTests
{
    [Fact]
    public void OneWattIsotropicAt1MeterGivesTheSquareRootOf30VoltPerMeter()
    {
        double field = FarField.ElectricFieldStrengthVoltPerMeter(eirpWatt: 1, distanceMeter: 1);

        Assert.Equal(Math.Sqrt(30), field, 1e-9);
    }

    [Fact]
    public void TenWattWith6DbiAt3MeterGivesAbout11Point52VoltPerMeter()
    {
        double eirp = FarField.EffectiveIsotropicRadiatedPowerWatt(10, gainDbi: 6);
        double field = FarField.ElectricFieldStrengthVoltPerMeter(eirp, distanceMeter: 3);

        Assert.Equal(39.811, eirp, 0.001);
        Assert.Equal(11.520, field, 0.001);
    }

    [Fact]
    public void TenVoltPerMeterAt3MeterNeeds30WattEirp()
    {
        // EIRP = (E · d)² / 30 = (10 · 3)² / 30
        Assert.Equal(30, FarField.RequiredEirpWatt(10, 3), 1e-9);
    }

    [Fact]
    public void RequiredEirpIsTheReverseOfTheFieldStrength()
    {
        double eirp = FarField.RequiredEirpWatt(electricFieldVoltPerMeter: 3, distanceMeter: 1);

        Assert.Equal(3, FarField.ElectricFieldStrengthVoltPerMeter(eirp, 1), 1e-12);
    }

    [Fact]
    public void AntennaInputPowerIsTheReverseOfTheEirp()
    {
        double eirp = FarField.EffectiveIsotropicRadiatedPowerWatt(10, gainDbi: 6);

        Assert.Equal(10, FarField.AntennaInputPowerForEirpWatt(eirp, gainDbi: 6), 1e-12);
    }

    [Fact]
    public void DoublingTheDistanceHalvesTheFieldStrength()
    {
        double near = FarField.ElectricFieldStrengthVoltPerMeter(5, 2);
        double far = FarField.ElectricFieldStrengthVoltPerMeter(5, 4);

        Assert.Equal(near / 2, far, 1e-12);
    }

    [Fact]
    public void PowerDensityAndFieldStrengthMatchTheFreeSpaceImpedance()
    {
        double powerDensity = FarField.PowerDensityWattPerSquareMeter(1, 1);
        double field = FarField.ElectricFieldStrengthVoltPerMeter(1, 1);

        Assert.Equal(1 / (4 * Math.PI), powerDensity, 1e-12);
        Assert.Equal(field * field / PhysicalConstants.FreeSpaceImpedance, powerDensity, 1e-12);
    }

    [Fact]
    public void OneVoltPerMeterCorrespondsToAbout2Point65MilliamperePerMeter()
    {
        Assert.Equal(2.6526e-3, FarField.MagneticFieldStrengthAmperePerMeter(1), 1e-7);
    }

    [Fact]
    public void OneVoltPerMeterIs120DecibelMicrovoltPerMeter()
    {
        Assert.Equal(120, FieldLevel.ToDecibelMicrovoltPerMeter(1), 1e-9);
        Assert.Equal(1, FieldLevel.FromDecibelMicrovoltPerMeter(120), 1e-12);
    }

    [Fact]
    public void TheMagneticFieldLevelIs51Point53DecibelBelowTheElectricFieldLevel()
    {
        double electricField = FieldLevel.FromDecibelMicrovoltPerMeter(100);
        double magneticField = FarField.MagneticFieldStrengthAmperePerMeter(electricField);

        Assert.Equal(48.47, FieldLevel.ToDecibelMicroamperePerMeter(magneticField), 0.01);
    }

    [Theory]
    [InlineData(0.3, FieldRegion.ReactiveNearField)]
    [InlineData(1, FieldRegion.Transition)]
    [InlineData(5, FieldRegion.FarField)]
    public void At100MegahertzTheFieldRegionDependsOnTheDistance(double distanceMeter, FieldRegion expected)
    {
        // At 100 MHz, λ is about 3 m and λ/2π is about 0.48 m.
        Assert.Equal(expected, FarField.GetFieldRegion(distanceMeter, 100e6));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void DistancesThatAreNotPositiveAreRejected(double distanceMeter)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => FarField.ElectricFieldStrengthVoltPerMeter(1, distanceMeter));
    }

    [Fact]
    public void AHalfWaveDipoleHas2Point15Dbi()
    {
        Assert.Equal(2.15, AntennaGain.DbdToDbi(0), 1e-12);
        Assert.Equal(0, AntennaGain.DbiToDbd(2.15), 1e-12);
    }

    [Fact]
    public void ThirtyDecibelMilliwattAreOneWatt()
    {
        Assert.Equal(1, LevelConverter.ToWatts(30, LevelUnit.DecibelMilliwatt), 1e-12);
        Assert.Equal(30, LevelConverter.FromWatts(1, LevelUnit.DecibelMilliwatt), 1e-12);
    }

    [Fact]
    public void ToWattsOnlyAcceptsPowerUnits()
    {
        Assert.Throws<ArgumentException>(() => LevelConverter.ToWatts(1, LevelUnit.Volt));
    }

    [Fact]
    public void ASmallAntennaHasItsReactiveNearFieldUpToLambdaOverTwoPi()
    {
        // 1 cm at λ = 1 m is small, so λ/2π = 0.159 m decides.
        Assert.Equal(1 / (2 * Math.PI), FarField.ReactiveNearFieldLimitMeter(0.01, 1), 1e-12);
    }

    [Fact]
    public void ALargeAntennaHasALargerReactiveNearField()
    {
        // D = 1 m at 1 GHz (λ = 0.3 m): 0.62 · √(1 / 0.3) = 1.132 m instead of λ/2π = 4.8 cm.
        double wavelengthMeter = PhysicalConstants.SpeedOfLight / 1e9;

        Assert.Equal(1.1324, FarField.ReactiveNearFieldLimitMeter(1, wavelengthMeter), 1e-3);
    }
}
