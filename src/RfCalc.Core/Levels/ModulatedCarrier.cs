namespace RfCalc.Core;

/// <summary>
/// The peak and average values of a sinusoidal carrier with optional amplitude modulation.
/// </summary>
/// <remarks>
/// The carrier is described by its RMS voltage across an impedance. A modulation depth of 0
/// stands for an unmodulated carrier. In that case, the peak values only differ from the
/// RMS values by the crest factor √2, and the PEP equals the carrier power.
/// </remarks>
public sealed class ModulatedCarrier
{
    private ModulatedCarrier()
    {
    }

    public double CarrierVoltageVolt { get; private init; }

    public double CarrierCurrentAmpere { get; private init; }

    public double CarrierPowerWatt { get; private init; }

    /// <summary>
    /// The highest instantaneous voltage at the peak of the envelope.
    /// </summary>
    public double PeakVoltageVolt { get; private init; }

    /// <summary>
    /// The highest instantaneous current at the peak of the envelope.
    /// </summary>
    public double PeakCurrentAmpere { get; private init; }

    /// <summary>
    /// The peak envelope power (PEP), which is the power averaged over one RF period
    /// at the highest point of the envelope.
    /// </summary>
    public double PeakEnvelopePowerWatt { get; private init; }

    /// <summary>
    /// The RMS voltage of the modulated signal. The sidebands add power,
    /// so it is higher than the carrier voltage.
    /// </summary>
    public double RmsVoltageVolt { get; private init; }

    public double RmsCurrentAmpere { get; private init; }

    public double AveragePowerWatt { get; private init; }

    public static ModulatedCarrier FromCarrierVoltage(double carrierVoltageVolt, double impedanceOhm, double modulationDepth)
    {
        Guard.Positive(carrierVoltageVolt);
        Guard.Positive(impedanceOhm);

        double carrierCurrent = carrierVoltageVolt / impedanceOhm;
        double carrierPower = carrierVoltageVolt * carrierVoltageVolt / impedanceOhm;

        double amplitudeFactor = AmplitudeModulation.PeakAmplitudeFactor(modulationDepth);
        double rmsFactor = AmplitudeModulation.RmsFactor(modulationDepth);

        return new ModulatedCarrier
        {
            CarrierVoltageVolt = carrierVoltageVolt,
            CarrierCurrentAmpere = carrierCurrent,
            CarrierPowerWatt = carrierPower,

            PeakVoltageVolt = SineWave.PeakFromRms(carrierVoltageVolt) * amplitudeFactor,
            PeakCurrentAmpere = SineWave.PeakFromRms(carrierCurrent) * amplitudeFactor,
            PeakEnvelopePowerWatt = carrierPower * AmplitudeModulation.PeakEnvelopePowerFactor(modulationDepth),

            RmsVoltageVolt = carrierVoltageVolt * rmsFactor,
            RmsCurrentAmpere = carrierCurrent * rmsFactor,
            AveragePowerWatt = carrierPower * AmplitudeModulation.AveragePowerFactor(modulationDepth),
        };
    }
}
