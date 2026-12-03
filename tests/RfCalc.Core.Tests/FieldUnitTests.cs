using RfCalc.Core;

namespace RfCalc.Core.Tests;

public class FieldUnitTests
{
    [Fact]
    public void OneVoltPerMeterIs120DecibelMicrovoltPerMeter()
    {
        Assert.Equal(120, FieldConverter.FromVoltPerMeter(1, FieldUnit.DecibelMicrovoltPerMeter), 1e-9);
    }

    [Fact]
    public void TheIcnirpReferenceLevelsBelongTogether()
    {
        // ICNIRP 1998, general public from 10 to 400 MHz: 28 V/m, 0.073 A/m, 0.092 µT and 2 W/m².
        // The table rounds its values, so they only agree within a few percent. The tolerance of 5 % also covers
        // the difference between 120π and the measured 376.73 Ω.
        Assert.Equal(0.073, FieldConverter.FromVoltPerMeter(28, FieldUnit.AmperePerMeter), 0.073 * 0.05);
        Assert.Equal(0.092, FieldConverter.FromVoltPerMeter(28, FieldUnit.Microtesla), 0.092 * 0.05);
        Assert.Equal(2, FieldConverter.FromVoltPerMeter(28, FieldUnit.WattPerSquareMeter), 2 * 0.05);
    }

    [Fact]
    public void TheMagneticLevelIs51Point53DecibelBelowTheElectricLevel()
    {
        double electricDb = FieldConverter.FromVoltPerMeter(3, FieldUnit.DecibelMicrovoltPerMeter);
        double magneticDb = FieldConverter.FromVoltPerMeter(3, FieldUnit.DecibelMicroamperePerMeter);
        double fluxDensityDb = FieldConverter.FromVoltPerMeter(3, FieldUnit.DecibelPicotesla);

        Assert.Equal(51.53, electricDb - magneticDb, 1e-2);
        Assert.Equal(1.98, fluxDensityDb - magneticDb, 1e-2);
    }

    [Fact]
    public void OneMilliwattPerSquareCentimeterIsTenWattPerSquareMeter()
    {
        double voltPerMeter = FieldConverter.ToVoltPerMeter(1, FieldUnit.MilliwattPerSquareCentimeter);

        Assert.Equal(10, FieldConverter.FromVoltPerMeter(voltPerMeter, FieldUnit.WattPerSquareMeter), 1e-9);
        Assert.Equal(1000, FieldConverter.FromVoltPerMeter(voltPerMeter, FieldUnit.MicrowattPerSquareCentimeter), 1e-6);
    }

    [Fact]
    public void EveryUnitComesBackUnchanged()
    {
        foreach (FieldUnit unit in FieldUnit.All)
        {
            double value = unit.Scale == Scale.Logarithmic ? 37.5 : 0.42;
            double voltPerMeter = FieldConverter.ToVoltPerMeter(value, unit);

            Assert.Equal(value, FieldConverter.FromVoltPerMeter(voltPerMeter, unit), 1e-9);
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void LinearValuesMustBePositive(double value)
    {
        Assert.False(FieldConverter.IsValidValue(value, FieldUnit.VoltPerMeter));
        Assert.True(FieldConverter.IsValidValue(value, FieldUnit.DecibelMicrovoltPerMeter));
    }

    [Fact]
    public void AnOverflowingLevelIsRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => FieldConverter.ToVoltPerMeter(10000, FieldUnit.DecibelMicrovoltPerMeter));
    }

    [Fact]
    public void APowerDensityThatOverflowsIsRejected()
    {
        // 1e160 V/m is a finite field, but E² / Z₀ overflows to infinity.
        Assert.Throws<ArgumentOutOfRangeException>(() => FieldConverter.FromVoltPerMeter(1e160, FieldUnit.WattPerSquareMeter));
    }
}
