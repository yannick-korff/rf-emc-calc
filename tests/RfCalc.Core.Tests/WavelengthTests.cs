using RfCalc.Core;

namespace RfCalc.Core.Tests;

public class WavelengthTests
{
    [Fact]
    public void At300MegahertzTheFreeSpaceWavelengthIsAboutOneMeter()
    {
        Assert.Equal(0.999308, Wavelength.InFreeSpaceMeter(300e6), 1e-6);
    }

    [Fact]
    public void At1GigahertzTheWavelengthInRg58IsAbout19Point8Centimeter()
    {
        double wavelength = Wavelength.InCableMeter(1e9, CablePreset.Rg58.VelocityFactor);

        Assert.Equal(0.197863, wavelength, 1e-6);
    }

    [Fact]
    public void TheWavelengthInACableIsShorterByTheVelocityFactor()
    {
        double freeSpace = Wavelength.InFreeSpaceMeter(100e6);
        double inCable = Wavelength.InCableMeter(100e6, 0.8);

        Assert.Equal(0.8 * freeSpace, inCable, 1e-12);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(0.66)]
    [InlineData(0.85)]
    public void FrequencyAndWavelengthConvertBackToTheSameFrequency(double velocityFactor)
    {
        const double frequencyHz = 433.92e6;

        double wavelength = Wavelength.InCableMeter(frequencyHz, velocityFactor);
        double frequencyAgain = Wavelength.FrequencyHzForCableWavelength(wavelength, velocityFactor);

        Assert.Equal(frequencyHz, frequencyAgain, 1e-3);
    }

    [Fact]
    public void AFreeSpaceWavelengthOf1MeterCorrespondsToAbout299Point79Megahertz()
    {
        Assert.Equal(299.792458e6, Wavelength.FrequencyHzForFreeSpaceWavelength(1), 1e-3);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(double.NaN)]
    public void FrequenciesAndLengthsThatAreNotPositiveAreRejected(double value)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Wavelength.InFreeSpaceMeter(value));
        Assert.Throws<ArgumentOutOfRangeException>(() => Wavelength.FrequencyHzForFreeSpaceWavelength(value));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1.2)]
    public void VelocityFactorsOutsideTheValidRangeAreRejected(double velocityFactor)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Wavelength.InCableMeter(100e6, velocityFactor));
    }
}
