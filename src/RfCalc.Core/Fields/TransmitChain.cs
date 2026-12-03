namespace RfCalc.Core;

/// <summary>
/// The chain from the amplifier to the field at a given distance:
/// transmit power → cable loss → antenna gain → field strength in the far field.
/// </summary>
/// <remarks>
/// The chain can be calculated in both directions. <see cref="FromTransmitPower"/> starts at the
/// amplifier and calculates the field, <see cref="ForTargetField"/> starts at the field and
/// calculates the power that the amplifier has to deliver. Both give the same set of values.
///
/// Over a conducting ground plane, as on an open area test site, the wave reflected by the ground
/// can add in phase to the direct wave. At most, the field doubles (+6 dB), and the power density
/// quadruples. The real gain depends on the heights and the frequency. For the field, this is the highest
/// value. For the power that a target field needs, it is the lowest, so free space is the safer estimate there.
/// </remarks>
public sealed class TransmitChain
{
    private TransmitChain()
    {
    }

    public double TransmitPowerWatt { get; private init; }

    /// <summary>
    /// The power that reaches the antenna after the cable loss.
    /// </summary>
    public double AntennaInputPowerWatt { get; private init; }

    public double EirpWatt { get; private init; }

    /// <summary>
    /// The effective radiated power refers to a half-wave dipole instead of an isotropic antenna.
    /// </summary>
    public double ErpWatt { get; private init; }

    public double ElectricFieldVoltPerMeter { get; private init; }

    public double MagneticFieldAmperePerMeter { get; private init; }

    public double PowerDensityWattPerSquareMeter { get; private init; }

    /// <summary>
    /// The highest field over a ground plane, relative to free space.
    /// </summary>
    public const double GroundPlaneFieldFactor = 2;

    public static TransmitChain FromTransmitPower(
        double transmitPowerWatt, double cableLossDb, double gainDbi, double distanceMeter, bool isOverGroundPlane = false)
    {
        Guard.Positive(transmitPowerWatt);
        Guard.Finite(cableLossDb);

        double antennaInputPower = transmitPowerWatt / Decibel.ToPowerRatio(cableLossDb);
        double eirp = FarField.EffectiveIsotropicRadiatedPowerWatt(antennaInputPower, gainDbi);

        return Create(transmitPowerWatt, antennaInputPower, eirp, distanceMeter, isOverGroundPlane);
    }

    public static TransmitChain ForTargetField(
        double electricFieldVoltPerMeter, double cableLossDb, double gainDbi, double distanceMeter, bool isOverGroundPlane = false)
    {
        Guard.Positive(electricFieldVoltPerMeter);
        Guard.Finite(cableLossDb);

        // Over a ground plane, the direct wave only has to give a part of the target field.
        double directField = electricFieldVoltPerMeter / FieldFactor(isOverGroundPlane);
        double eirp = FarField.RequiredEirpWatt(directField, distanceMeter);
        double antennaInputPower = FarField.AntennaInputPowerForEirpWatt(eirp, gainDbi);
        double transmitPower = antennaInputPower * Decibel.ToPowerRatio(cableLossDb);

        return Create(transmitPower, antennaInputPower, eirp, distanceMeter, isOverGroundPlane);
    }

    private static double FieldFactor(bool isOverGroundPlane)
    {
        return isOverGroundPlane ? GroundPlaneFieldFactor : 1;
    }

    private static TransmitChain Create(
        double transmitPowerWatt, double antennaInputPowerWatt, double eirpWatt, double distanceMeter, bool isOverGroundPlane)
    {
        double electricField = FarField.ElectricFieldStrengthVoltPerMeter(eirpWatt, distanceMeter) * FieldFactor(isOverGroundPlane);

        return new TransmitChain
        {
            TransmitPowerWatt = transmitPowerWatt,
            AntennaInputPowerWatt = antennaInputPowerWatt,
            EirpWatt = eirpWatt,
            ErpWatt = eirpWatt / Decibel.ToPowerRatio(AntennaGain.DipoleGainDbi),
            ElectricFieldVoltPerMeter = electricField,
            MagneticFieldAmperePerMeter = FarField.MagneticFieldStrengthAmperePerMeter(electricField),

            // S = E² / Z₀, so it follows the field, also over a ground plane.
            PowerDensityWattPerSquareMeter = electricField * electricField / PhysicalConstants.FreeSpaceImpedance,
        };
    }
}
