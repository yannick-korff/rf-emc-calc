namespace RfCalc.Core;

/// <summary>
/// The chain from the amplifier to the field at a given distance:
/// transmit power → cable loss → antenna gain → field strength in the far field.
/// </summary>
/// <remarks>
/// The chain can be calculated in both directions. <see cref="FromTransmitPower"/> starts at the
/// amplifier and calculates the field, <see cref="ForTargetField"/> starts at the field and
/// calculates the power that the amplifier has to deliver. Both give the same set of values.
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

    public static TransmitChain FromTransmitPower(double transmitPowerWatt, double cableLossDb, double gainDbi, double distanceMeter)
    {
        Guard.Positive(transmitPowerWatt);
        Guard.Finite(cableLossDb);

        double antennaInputPower = transmitPowerWatt / Decibel.ToPowerRatio(cableLossDb);
        double eirp = FarField.EffectiveIsotropicRadiatedPowerWatt(antennaInputPower, gainDbi);

        return Create(transmitPowerWatt, antennaInputPower, eirp, distanceMeter);
    }

    public static TransmitChain ForTargetField(double electricFieldVoltPerMeter, double cableLossDb, double gainDbi, double distanceMeter)
    {
        Guard.Finite(cableLossDb);

        double eirp = FarField.RequiredEirpWatt(electricFieldVoltPerMeter, distanceMeter);
        double antennaInputPower = FarField.AntennaInputPowerForEirpWatt(eirp, gainDbi);
        double transmitPower = antennaInputPower * Decibel.ToPowerRatio(cableLossDb);

        return Create(transmitPower, antennaInputPower, eirp, distanceMeter);
    }

    private static TransmitChain Create(double transmitPowerWatt, double antennaInputPowerWatt, double eirpWatt, double distanceMeter)
    {
        double electricField = FarField.ElectricFieldStrengthVoltPerMeter(eirpWatt, distanceMeter);

        return new TransmitChain
        {
            TransmitPowerWatt = transmitPowerWatt,
            AntennaInputPowerWatt = antennaInputPowerWatt,
            EirpWatt = eirpWatt,
            ErpWatt = eirpWatt / Decibel.ToPowerRatio(AntennaGain.DipoleGainDbi),
            ElectricFieldVoltPerMeter = electricField,
            MagneticFieldAmperePerMeter = FarField.MagneticFieldStrengthAmperePerMeter(electricField),
            PowerDensityWattPerSquareMeter = FarField.PowerDensityWattPerSquareMeter(eirpWatt, distanceMeter),
        };
    }
}
