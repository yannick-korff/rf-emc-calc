namespace RfCalc.Core;

/// <summary>
/// Converts between frequency and wavelength in free space and in a cable.
/// In free space, λ = c / f applies. In a cable, the wave is slower by the
/// velocity factor, so the wavelength is shorter: λ = VF · c / f.
/// </summary>
public static class Wavelength
{
    public static double InFreeSpaceMeter(double frequencyHz)
    {
        return InCableMeter(frequencyHz, velocityFactor: 1);
    }

    public static double InCableMeter(double frequencyHz, double velocityFactor)
    {
        Guard.Positive(frequencyHz);
        VelocityFactor.Check(velocityFactor);

        return velocityFactor * PhysicalConstants.SpeedOfLight / frequencyHz;
    }

    public static double FrequencyHzForFreeSpaceWavelength(double wavelengthMeter)
    {
        return FrequencyHzForCableWavelength(wavelengthMeter, velocityFactor: 1);
    }

    public static double FrequencyHzForCableWavelength(double wavelengthMeter, double velocityFactor)
    {
        Guard.Positive(wavelengthMeter);
        VelocityFactor.Check(velocityFactor);

        return velocityFactor * PhysicalConstants.SpeedOfLight / wavelengthMeter;
    }
}
