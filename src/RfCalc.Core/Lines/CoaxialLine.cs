namespace RfCalc.Core;

/// <summary>
/// The characteristic impedance and the line constants of a coaxial line from its geometry.
/// </summary>
/// <remarks>
/// The characteristic impedance only depends on the ratio of the diameters and on the dielectric:
/// Z₀ = 60 Ω / √εr · ln(D / d), with the inner conductor diameter d and the inner diameter D
/// of the outer conductor. For 50 Ω, D / d is about 2.3 with air and about 3.5 with solid PE.
///
/// The capacitance and inductance per meter follow from Z₀ and the propagation speed v = c / √εr:
/// C' = 1 / (v · Z₀) and L' = Z₀ / v. A 50 Ω cable with solid PE has about 100 pF/m and 250 nH/m.
/// Real cables deviate a little from the formula, for example because of stranded inner conductors,
/// foam dielectrics and tolerances.
/// </remarks>
public static class CoaxialLine
{
    /// <summary>
    /// The factor Z_free / 2π, which is exactly 60 Ω with Z_free = 120π Ω.
    /// </summary>
    private const double GeometryFactorOhm = PhysicalConstants.FreeSpaceImpedance / (2 * Math.PI);

    public static bool IsValidGeometry(double innerDiameter, double outerDiameter)
    {
        return double.IsFinite(innerDiameter) && double.IsFinite(outerDiameter)
            && innerDiameter > 0 && outerDiameter > innerDiameter;
    }

    /// <summary>
    /// Both diameters must be in the same unit, because only their ratio counts.
    /// </summary>
    public static double CharacteristicImpedanceOhm(double innerDiameter, double outerDiameter, double relativePermittivity)
    {
        if (!IsValidGeometry(innerDiameter, outerDiameter))
        {
            throw new ArgumentOutOfRangeException(nameof(outerDiameter), outerDiameter, "The outer diameter must be larger than the inner diameter.");
        }

        double velocityFactor = VelocityFactor.FromRelativePermittivity(relativePermittivity);

        return GeometryFactorOhm * velocityFactor * Math.Log(outerDiameter / innerDiameter);
    }

    /// <summary>
    /// The ratio D / d that gives the wanted characteristic impedance. This is the reverse of
    /// <see cref="CharacteristicImpedanceOhm"/>: D / d = e^(Z₀ · √εr / 60 Ω).
    /// </summary>
    public static double DiameterRatio(double characteristicImpedanceOhm, double relativePermittivity)
    {
        Guard.Positive(characteristicImpedanceOhm);
        double velocityFactor = VelocityFactor.FromRelativePermittivity(relativePermittivity);

        return Math.Exp(characteristicImpedanceOhm / (GeometryFactorOhm * velocityFactor));
    }

    public static double CapacitancePerMeterFarad(double characteristicImpedanceOhm, double relativePermittivity)
    {
        Guard.Positive(characteristicImpedanceOhm);
        return 1 / (PropagationSpeed(relativePermittivity) * characteristicImpedanceOhm);
    }

    public static double InductancePerMeterHenry(double characteristicImpedanceOhm, double relativePermittivity)
    {
        Guard.Positive(characteristicImpedanceOhm);
        return characteristicImpedanceOhm / PropagationSpeed(relativePermittivity);
    }

    /// <summary>
    /// The cutoff frequency of TE₁₁, the first mode above the TEM mode: f_c ≈ 2·v / (π·(D + d)),
    /// where π·(D + d) / 2 is the mean circumference (Pozar, Microwave Engineering, chapter 3.5).
    /// Above it, the line is no longer a clean TEM line. Both diameters are in meters here.
    /// </summary>
    public static double HigherModeCutoffHz(double innerDiameterMeter, double outerDiameterMeter, double relativePermittivity)
    {
        if (!IsValidGeometry(innerDiameterMeter, outerDiameterMeter))
        {
            throw new ArgumentOutOfRangeException(nameof(outerDiameterMeter), outerDiameterMeter, "The outer diameter must be larger than the inner diameter.");
        }

        double meanCircumference = Math.PI * (innerDiameterMeter + outerDiameterMeter) / 2;
        return PropagationSpeed(relativePermittivity) / meanCircumference;
    }

    private static double PropagationSpeed(double relativePermittivity)
    {
        return VelocityFactor.FromRelativePermittivity(relativePermittivity) * PhysicalConstants.SpeedOfLight;
    }
}
