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
    public static double EffectiveIsotropicRadiatedPowerWatt(double antennaInputPowerWatt, double gainDbi)
    {
        Guard.Positive(antennaInputPowerWatt);
        Guard.Finite(gainDbi);

        return antennaInputPowerWatt * Decibel.ToPowerRatio(gainDbi);
    }

    /// <summary>
    /// The power at the antenna input that is needed for the given EIRP.
    /// This is the reverse of <see cref="EffectiveIsotropicRadiatedPowerWatt"/>.
    /// </summary>
    public static double AntennaInputPowerForEirpWatt(double eirpWatt, double gainDbi)
    {
        Guard.Positive(eirpWatt);
        Guard.Finite(gainDbi);

        return eirpWatt / Decibel.ToPowerRatio(gainDbi);
    }

    public static double PowerDensityWattPerSquareMeter(double eirpWatt, double distanceMeter)
    {
        Guard.Positive(eirpWatt);
        Guard.Positive(distanceMeter);

        return eirpWatt / (4 * Math.PI * distanceMeter * distanceMeter);
    }

    public static double ElectricFieldStrengthVoltPerMeter(double eirpWatt, double distanceMeter)
    {
        double powerDensity = PowerDensityWattPerSquareMeter(eirpWatt, distanceMeter);

        // S = E² / Z₀
        return Math.Sqrt(powerDensity * PhysicalConstants.FreeSpaceImpedance);
    }

    /// <summary>
    /// The EIRP that is needed for a target field strength at the given distance.
    /// This is the reverse of <see cref="ElectricFieldStrengthVoltPerMeter"/>: EIRP = (E · d)² / 30.
    /// </summary>
    public static double RequiredEirpWatt(double electricFieldVoltPerMeter, double distanceMeter)
    {
        Guard.Positive(electricFieldVoltPerMeter);
        Guard.Positive(distanceMeter);

        double fieldTimesDistance = electricFieldVoltPerMeter * distanceMeter;
        return fieldTimesDistance * fieldTimesDistance * 4 * Math.PI / PhysicalConstants.FreeSpaceImpedance;
    }

    /// <summary>
    /// In the far field, E and H are linked by the free-space impedance: H = E / Z₀.
    /// </summary>
    public static double MagneticFieldStrengthAmperePerMeter(double electricFieldVoltPerMeter)
    {
        Guard.Positive(electricFieldVoltPerMeter);

        return electricFieldVoltPerMeter / PhysicalConstants.FreeSpaceImpedance;
    }

    /// <summary>
    /// Decides in which field region the given distance lies, for an antenna that is small compared to λ.
    /// The limits λ/2π and λ are common rules of thumb.
    /// </summary>
    public static FieldRegion GetFieldRegion(double distanceMeter, double frequencyHz)
    {
        return GetFieldRegion(distanceMeter, frequencyHz, antennaSizeMeter: null);
    }

    /// <summary>
    /// Decides in which field region the given distance lies. With the largest dimension D of the
    /// antenna, the limits grow for large antennas, as in <see cref="ReactiveNearFieldLimitMeter(double, double)"/>
    /// and <see cref="FarFieldStartDistanceMeter"/>. Without D, the antenna is taken as small.
    /// </summary>
    /// <remarks>
    /// The limits are rules of thumb with soft boundaries, not sharp edges.
    /// </remarks>
    public static FieldRegion GetFieldRegion(double distanceMeter, double frequencyHz, double? antennaSizeMeter)
    {
        Guard.Positive(distanceMeter);
        double wavelength = Wavelength.InFreeSpaceMeter(frequencyHz);

        double reactiveLimit = antennaSizeMeter is double size
            ? ReactiveNearFieldLimitMeter(size, wavelength)
            : ReactiveNearFieldLimitMeter(wavelength);
        double farFieldStart = antennaSizeMeter is double sizeForFarField
            ? FarFieldStartDistanceMeter(sizeForFarField, wavelength)
            : wavelength;

        if (distanceMeter < reactiveLimit)
        {
            return FieldRegion.ReactiveNearField;
        }

        if (distanceMeter < farFieldStart)
        {
            // Only a large antenna has a radiating near field. For a small one, λ decides.
            return farFieldStart > wavelength ? FieldRegion.RadiatingNearField : FieldRegion.Transition;
        }

        return FieldRegion.FarField;
    }

    /// <summary>
    /// The outer limit λ/2π of the reactive near field of a small antenna.
    /// </summary>
    public static double ReactiveNearFieldLimitMeter(double wavelengthMeter)
    {
        return wavelengthMeter / (2 * Math.PI);
    }

    /// <summary>
    /// The outer limit of the reactive near field of an antenna with the largest dimension D.
    /// </summary>
    /// <remarks>
    /// In the reactive near field, energy is stored in the field and swings back and forth, mostly in E
    /// for a short dipole and mostly in H for a loop. For a small antenna, this region ends at λ/2π.
    /// For an antenna that is large compared to λ, it reaches farther, to about 0.62·√(D³/λ)
    /// (Balanis, Antenna Theory). The larger of both is used, so the limit grows smoothly from
    /// small to large antennas.
    /// </remarks>
    public static double ReactiveNearFieldLimitMeter(double antennaSizeMeter, double wavelengthMeter)
    {
        Guard.Positive(antennaSizeMeter);
        Guard.Positive(wavelengthMeter);

        double largeAntennaLimit = 0.62 * Math.Sqrt(antennaSizeMeter * antennaSizeMeter * antennaSizeMeter / wavelengthMeter);
        return Math.Max(ReactiveNearFieldLimitMeter(wavelengthMeter), largeAntennaLimit);
    }

    /// <summary>
    /// The Fraunhofer distance 2·D² / λ for an antenna with the largest dimension D.
    /// Beyond it, the path differences from the different parts of the antenna are small enough
    /// (below λ/16), so the antenna looks like a point source.
    /// </summary>
    public static double FraunhoferDistanceMeter(double antennaSizeMeter, double wavelengthMeter)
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
    public static double FarFieldStartDistanceMeter(double antennaSizeMeter, double wavelengthMeter)
    {
        return Math.Max(FraunhoferDistanceMeter(antennaSizeMeter, wavelengthMeter), wavelengthMeter);
    }
}
