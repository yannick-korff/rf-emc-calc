using RfCalc.Core;

namespace RfCalc.Core.Tests;

public class VelocityFactorTests
{
    [Fact]
    public void SolidPolyethyleneWithPermittivity2Point25HasAVelocityFactorOfTwoThirds()
    {
        Assert.Equal(2.0 / 3.0, VelocityFactor.FromRelativePermittivity(2.25), 1e-12);
    }

    [Fact]
    public void PtfeWithPermittivity2Point1HasAVelocityFactorOfAbout0Point69()
    {
        Assert.Equal(0.690066, VelocityFactor.FromRelativePermittivity(2.1), 1e-6);
    }

    [Fact]
    public void VacuumHasAVelocityFactorOfOne()
    {
        Assert.Equal(1, VelocityFactor.FromRelativePermittivity(1), 1e-12);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(0.66)]
    [InlineData(0.1)]
    public void VelocityFactorAndPermittivityConvertBackToTheSameValue(double velocityFactor)
    {
        double permittivity = VelocityFactor.ToRelativePermittivity(velocityFactor);

        Assert.Equal(velocityFactor, VelocityFactor.FromRelativePermittivity(permittivity), 1e-12);
    }

    [Theory]
    [InlineData(0.99)]
    [InlineData(0)]
    [InlineData(double.NaN)]
    public void PermittivitiesBelowOneAreRejected(double relativePermittivity)
    {
        Assert.False(VelocityFactor.IsValidRelativePermittivity(relativePermittivity));
        Assert.Throws<ArgumentOutOfRangeException>(() => VelocityFactor.FromRelativePermittivity(relativePermittivity));
    }

    [Fact]
    public void EveryCablePresetHasAValidVelocityFactorAndAUniqueName()
    {
        var names = new HashSet<string>();
        foreach (CablePreset preset in CablePreset.All)
        {
            Assert.True(VelocityFactor.IsValid(preset.VelocityFactor), $"{preset.Name} has an invalid velocity factor.");
            Assert.True(names.Add(preset.Name), $"The name {preset.Name} is used twice.");
        }
    }
}
