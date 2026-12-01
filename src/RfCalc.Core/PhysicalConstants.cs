namespace RfCalc.Core;

public static class PhysicalConstants
{
    /// <summary>
    /// The speed of light in vacuum in m/s. The value is exact by definition of the metre.
    /// </summary>
    public const double SpeedOfLight = 299_792_458;

    /// <summary>
    /// The wave impedance of free space in Ω. In EMC practice, 120·π ≈ 377 Ω is used.
    /// The measured value is about 376.73 Ω, the difference is below 0.01 dB.
    /// </summary>
    public const double FreeSpaceImpedance = 120 * Math.PI;
}
