namespace RfCalc.Core;

/// <summary>
/// Calculates the field of an antenna in the far field in free space.
/// </summary>
/// <remarks>
/// The power that is radiated by an isotropic antenna spreads evenly over a sphere
/// with the area 4π·d². The antenna gain concentrates this power in one direction.
/// Thus, the power density is S = P · G / (4π · d²). With S = E² / Z₀ and Z₀ = 120π Ω,
/// the field strength is E = √(30 · P · G) / d.
/// Reflections, for example from the ground or the walls of a chamber, are not taken into account.
/// </remarks>
public static class FarField
{
    /// <summary>
    /// The effective isotropic radiated power (EIRP) is the power that an isotropic
    /// antenna would need to produce the same field in the main direction.
    /// </summary>
    public static double EffectiveIsotropicRadiatedPower(double antennaInputPowerWatt, double gainDbi)
    {
        Guard.Positive(antennaInputPowerWatt);
        Guard.Finite(gainDbi);

        return antennaInputPowerWatt * Decibel.ToPowerRatio(gainDbi);
    }

    /// <summary>
    /// The power at the antenna input that is needed for the given EIRP.
    /// This is the reverse of <see cref="EffectiveIsotropicRadiatedPower"/>.
    /// </summary>
    public static double AntennaInputPowerForEirp(double eirpWatt, double gainDbi)
    {
        Guard.Positive(eirpWatt);
        Guard.Finite(gainDbi);

        return eirpWatt / Decibel.ToPowerRatio(gainDbi);
    }

    public static double PowerDensity(double eirpWatt, double distanceMeter)
    {
        Guard.Positive(eirpWatt);
        Guard.Positive(distanceMeter);

        return eirpWatt / (4 * Math.PI * distanceMeter * distanceMeter);
    }

    public static double ElectricFieldStrength(double eirpWatt, double distanceMeter)
    {
        double powerDensity = PowerDensity(eirpWatt, distanceMeter);

        // S = E² / Z₀
        return Math.Sqrt(powerDensity * PhysicalConstants.FreeSpaceImpedance);
    }

    /// <summary>
    /// The EIRP that is needed for a target field strength at the given distance.
    /// This is the reverse of <see cref="ElectricFieldStrength"/>: EIRP = (E · d)² / 30.
    /// </summary>
    public static double RequiredEirp(double electricFieldVoltPerMeter, double distanceMeter)
    {
        Guard.Positive(electricFieldVoltPerMeter);
        Guard.Positive(distanceMeter);

        double fieldTimesDistance = electricFieldVoltPerMeter * distanceMeter;
        return fieldTimesDistance * fieldTimesDistance * 4 * Math.PI / PhysicalConstants.FreeSpaceImpedance;
    }

    /// <summary>
    /// In the far field, E and H are linked by the free-space impedance: H = E / Z₀.
    /// </summary>
    public static double MagneticFieldStrength(double electricFieldVoltPerMeter)
    {
        Guard.Positive(electricFieldVoltPerMeter);

        return electricFieldVoltPerMeter / PhysicalConstants.FreeSpaceImpedance;
    }

    /// <summary>
    /// Decides in which field region the given distance lies.
    /// The limits λ/2π and λ are common rules of thumb for small antennas.
    /// </summary>
    public static FieldRegion GetFieldRegion(double distanceMeter, double frequencyHz)
    {
        Guard.Positive(distanceMeter);
        double wavelength = Wavelength.InFreeSpace(frequencyHz);

        if (distanceMeter < ReactiveNearFieldLimit(wavelength))
        {
            return FieldRegion.ReactiveNearField;
        }

        if (distanceMeter < wavelength)
        {
            return FieldRegion.Transition;
        }

        return FieldRegion.FarField;
    }

    /// <summary>
    /// Below λ/2π, the reactive near field dominates.
    /// </summary>
    public static double ReactiveNearFieldLimit(double wavelengthMeter)
    {
        return wavelengthMeter / (2 * Math.PI);
    }

    /// <summary>
    /// The Fraunhofer distance 2·D² / λ for an antenna with the largest dimension D.
    /// Beyond it, the path differences from the different parts of the antenna are small enough
    /// (below λ/16), so the antenna looks like a point source.
    /// </summary>
    public static double FraunhoferDistance(double antennaSizeMeter, double wavelengthMeter)
    {
        Guard.Positive(antennaSizeMeter);
        Guard.Positive(wavelengthMeter);

        return 2 * antennaSizeMeter * antennaSizeMeter / wavelengthMeter;
    }

    /// <summary>
    /// The distance where the far field starts. Both conditions must be met: the distance must be
    /// beyond the Fraunhofer distance of the antenna and at least one wavelength.
    /// For small antennas, λ decides, and for large antennas, 2·D² / λ decides.
    /// </summary>
    public static double FarFieldStartDistance(double antennaSizeMeter, double wavelengthMeter)
    {
        return Math.Max(FraunhoferDistance(antennaSizeMeter, wavelengthMeter), wavelengthMeter);
    }
}
