namespace RfCalc.Core;

/// <summary>
/// The region around an antenna, which decides whether far-field formulas can be used.
/// </summary>
public enum FieldRegion
{
    /// <summary>
    /// Closer than λ/2π, or closer than 0.62·√(D³/λ) for a large antenna. E and H are not linked by
    /// the free-space impedance, so the far-field formulas do not apply.
    /// </summary>
    ReactiveNearField,

    /// <summary>
    /// Between the reactive near field and λ, for an antenna whose 2·D²/λ is below λ. The far-field formulas
    /// only give an estimate. For a short dipole, E is still close, but H from E / Z₀ is too low.
    /// For a loop, it is the other way round.
    /// </summary>
    Transition,

    /// <summary>
    /// The radiating near field or Fresnel region of an antenna that is large compared to λ, between
    /// its reactive near field and the Fraunhofer distance 2·D²/λ. The field already radiates, but the
    /// antenna is not yet a point source, so its pattern and gain do not apply yet.
    /// </summary>
    RadiatingNearField,

    /// <summary>
    /// Beyond λ and beyond 2·D²/λ. The far-field formulas apply.
    /// </summary>
    FarField,
}
