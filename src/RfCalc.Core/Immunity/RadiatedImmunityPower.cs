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
/// The carrier power is calculated with the far-field formula in free space. A mismatched antenna
/// reflects part of the forward power, so the amplifier has to deliver 1 / (1 − |Γ|²) times the power,
/// for example 0.51 dB more at VSWR 2. A gain from the antenna factor already includes the mismatch.
/// In a real test, the field is calibrated, so the margin covers the difference to the calculation,
/// the field uniformity and the compression of the amplifier.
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
    /// The RMS field strength at the peak of the modulation envelope. The instantaneous peak is √2 times higher.
    /// </summary>
    public double PeakFieldVoltPerMeter { get; private init; }

    /// <summary>
    /// The loss from the reflection at the antenna, −10·lg(1 − |Γ|²). It is 0 dB for a matched antenna.
    /// </summary>
    public double AntennaMismatchLossDb { get; private init; }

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
        double marginDb,
        double antennaVswr = 1)
    {
        Guard.Finite(marginDb);

        // The antenna takes 1 − |Γ|² of the forward power, the rest goes back to the amplifier.
        double mismatchLossDb = ReflectionCoefficient.FromVswr(antennaVswr).MismatchLossDb;

        TransmitChain carrier = TransmitChain.ForTargetField(testLevelVoltPerMeter, cableLossDb, gainDbi, distanceMeter);
        double carrierPower = carrier.TransmitPowerWatt * Decibel.ToPowerRatio(mismatchLossDb);
        double peakEnvelopePower = carrierPower * AmplitudeModulation.PeakEnvelopePowerFactor(modulationDepth);

        return new RadiatedImmunityPower
        {
            CarrierPowerWatt = carrierPower,
            PeakEnvelopePowerWatt = peakEnvelopePower,
            AveragePowerWatt = carrierPower * AmplitudeModulation.AveragePowerFactor(modulationDepth),
            PeakFieldVoltPerMeter = testLevelVoltPerMeter * AmplitudeModulation.PeakAmplitudeFactor(modulationDepth),
            RequiredAmplifierPowerWatt = peakEnvelopePower * Decibel.ToPowerRatio(marginDb),
            AntennaMismatchLossDb = mismatchLossDb,
        };
    }
}
