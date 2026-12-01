namespace RfCalc.Core;

/// <summary>
/// The velocity factor is the ratio of the propagation speed in a cable to the speed of light.
/// It depends on the dielectric of the cable, so VF = 1 / √εr applies.
/// </summary>
public static class VelocityFactor
{
    /// <summary>
    /// A velocity factor must be greater than 0 and at most 1,
    /// because a wave in a cable cannot be faster than in vacuum.
    /// </summary>
    public static bool IsValid(double velocityFactor)
    {
        return double.IsFinite(velocityFactor) && velocityFactor > 0 && velocityFactor <= 1;
    }

    /// <summary>
    /// The relative permittivity is at least 1, which corresponds to vacuum.
    /// </summary>
    public static bool IsValidRelativePermittivity(double relativePermittivity)
    {
        return double.IsFinite(relativePermittivity) && relativePermittivity >= 1;
    }

    public static double FromRelativePermittivity(double relativePermittivity)
    {
        if (!IsValidRelativePermittivity(relativePermittivity))
        {
            throw new ArgumentOutOfRangeException(nameof(relativePermittivity), relativePermittivity, "The relative permittivity must be at least 1.");
        }

        return 1 / Math.Sqrt(relativePermittivity);
    }

    public static double ToRelativePermittivity(double velocityFactor)
    {
        Check(velocityFactor);
        return 1 / (velocityFactor * velocityFactor);
    }

    internal static void Check(double velocityFactor)
    {
        if (!IsValid(velocityFactor))
        {
            throw new ArgumentOutOfRangeException(nameof(velocityFactor), velocityFactor, "The velocity factor must be greater than 0 and at most 1.");
        }
    }
}
