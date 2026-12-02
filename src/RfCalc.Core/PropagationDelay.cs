namespace RfCalc.Core;

/// <summary>
/// Calculates how long a wave needs for a given length in free space or in a cable.
/// </summary>
/// <remarks>
/// In free space, the wave needs about 3.34 ns per meter. In a cable, it is slower by the
/// velocity factor, so 1 m of RG-58 with VF = 0.66 takes about 5 ns.
/// </remarks>
public static class PropagationDelay
{
    public static double InFreeSpaceSecond(double lengthMeter)
    {
        return InCableSecond(lengthMeter, velocityFactor: 1);
    }

    public static double InCableSecond(double lengthMeter, double velocityFactor)
    {
        Guard.Positive(lengthMeter);
        VelocityFactor.Check(velocityFactor);

        return lengthMeter / (velocityFactor * PhysicalConstants.SpeedOfLight);
    }
}
