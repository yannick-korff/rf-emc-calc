namespace RfCalc.Core;

/// <summary>
/// The region around an antenna, which decides whether far-field formulas can be used.
/// </summary>
public enum FieldRegion
{
    /// <summary>
    /// Closer than λ/2π. E and H are not linked by the free-space impedance,
    /// so the far-field formulas do not apply.
    /// </summary>
    ReactiveNearField,

    /// <summary>
    /// Between λ/2π and λ. The far-field formulas only give a rough estimate.
    /// </summary>
    Transition,

    /// <summary>
    /// Farther than λ. The far-field formulas apply, as long as the antenna is small
    /// compared to the distance.
    /// </summary>
    FarField,
}
