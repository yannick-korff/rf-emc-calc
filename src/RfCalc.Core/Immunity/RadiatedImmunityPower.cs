namespace RfCalc.Core;

/// <summary>
/// Estimates the power an amplifier has to deliver for a radiated immunity test
/// according to IEC 61000-4-3.
/// </summary>
/// <remarks>
/// The test level, for example 10 V/m, is the field strength of the unmodulated carrier.
/// During the test, the carrier is modulated with 80 % AM, so the peak field is 1.8 times the
/// test level and the peak envelope power (PEP) is 1.8² = 3.24 times the carrier power.
/// The amplifier has to deliver this PEP without saturation, otherwise the modulation is distorted.
///
/// The carrier power is calculated with the far-field formula in free space. In a real test,
/// the field is calibrated, so the margin covers the difference to the calculation, the field
/// uniformity and the compression of the amplifier.
/// </remarks>
public sealed class RadiatedImmunityPower
{
    private RadiatedImmunityPower()
    {
    }

    /// <summary>
    /// The power of the unmodulated carrier at the amplifier output that gives the test level.
    /// </summary>
    public double CarrierPowerWatt { get; private init; }

    /// <summary>
    /// The power at the peak of the modulation envelope.
    /// </summary>
    public double PeakEnvelopePowerWatt { get; private init; }

    /// <summary>
    /// The power averaged over the modulation, which heats the amplifier and the cable.
    /// </summary>
    public double AveragePowerWatt { get; private init; }

    /// <summary>
    /// The field strength at the peak of the modulation envelope.
    /// </summary>
    public double PeakFieldVoltPerMeter { get; private init; }

    /// <summary>
    /// The peak envelope power plus the margin. The amplifier should be rated for at least this power.
    /// </summary>
    public double RequiredAmplifierPowerWatt { get; private init; }

    public static RadiatedImmunityPower ForTestLevel(
        double testLevelVoltPerMeter,
        double modulationDepth,
        double cableLossDb,
        double gainDbi,
        double distanceMeter,
        double marginDb)
    {
        Guard.Finite(marginDb);

        TransmitChain carrier = TransmitChain.ForTargetField(testLevelVoltPerMeter, cableLossDb, gainDbi, distanceMeter);
        double carrierPower = carrier.TransmitPowerWatt;
        double peakEnvelopePower = carrierPower * AmplitudeModulation.PeakEnvelopePowerFactor(modulationDepth);

        return new RadiatedImmunityPower
        {
            CarrierPowerWatt = carrierPower,
            PeakEnvelopePowerWatt = peakEnvelopePower,
            AveragePowerWatt = carrierPower * AmplitudeModulation.AveragePowerFactor(modulationDepth),
            PeakFieldVoltPerMeter = testLevelVoltPerMeter * AmplitudeModulation.PeakAmplitudeFactor(modulationDepth),
            RequiredAmplifierPowerWatt = peakEnvelopePower * Decibel.ToPowerRatio(marginDb),
        };
    }
}
