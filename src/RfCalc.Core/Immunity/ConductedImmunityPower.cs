namespace RfCalc.Core;

/// <summary>
/// Estimates the power an amplifier has to deliver for a conducted immunity test
/// according to IEC 61000-4-6 with a coupling/decoupling network (CDN).
/// </summary>
/// <remarks>
/// The test level U₀ is the open-circuit voltage at the EUT port of the CDN. The generator side
/// has a common-mode impedance of 150 Ω: the 50 Ω of the amplifier with its attenuator, and
/// 100 Ω inside the CDN. The CDN adds the 100 Ω in series, so the attenuator output is a 50 Ω source
/// with the EMF U₀. Its available power, into a matched 50 Ω load, is (U₀ / 2)² / 50, and the amplifier
/// has to deliver that times the attenuation. This is the power to rate the amplifier for. The CDN with
/// the EUT is not a matched load, so less power actually flows into it.
///
/// Into the 150 Ω of the EUT, the voltage is U₀ / 2. During the calibration, a 150 Ω to 50 Ω
/// adapter is used, so the measuring receiver sees U₀ / 6.
///
/// As for radiated immunity, the level is set with the unmodulated carrier and then modulated
/// with 80 % AM, so the amplifier has to deliver 3.24 times the carrier power at the peak.
/// </remarks>
public sealed class ConductedImmunityPower
{
    /// <summary>
    /// The attenuator between the amplifier and the CDN as used in IEC 61000-4-6.
    /// It reduces the mismatch that the amplifier sees.
    /// </summary>
    public const double StandardAttenuatorDb = 6;

    /// <summary>
    /// The common-mode impedance of the source as seen by the EUT: 50 Ω of the amplifier side
    /// and 100 Ω inside the CDN.
    /// </summary>
    public const double SourceImpedanceOhm = 150;

    private const double AmplifierImpedanceOhm = 50;

    private ConductedImmunityPower()
    {
    }

    /// <summary>
    /// The voltage at the 50 Ω measuring receiver behind the 150 Ω to 50 Ω adapter, U₀ / 6.
    /// </summary>
    public double CalibrationVoltageVolt { get; private init; }

    /// <summary>
    /// The available power of the unmodulated carrier at the amplifier output, into a matched 50 Ω load.
    /// </summary>
    public double CarrierPowerWatt { get; private init; }

    public double PeakEnvelopePowerWatt { get; private init; }

    /// <summary>
    /// The power averaged over the modulation, which sets the thermal rating of the attenuator.
    /// The amplifier is rated for the PEP.
    /// </summary>
    public double AveragePowerWatt { get; private init; }

    /// <summary>
    /// The peak envelope power plus the margin. The amplifier should be rated for at least this power.
    /// </summary>
    public double RequiredAmplifierPowerWatt { get; private init; }

    public static ConductedImmunityPower ForTestLevel(
        double testLevelVolt,
        double modulationDepth,
        double attenuatorDb,
        double marginDb)
    {
        Guard.Positive(testLevelVolt);
        Guard.NotNegative(attenuatorDb);
        Guard.Finite(marginDb);

        // A 50 Ω source with the EMF U₀ delivers U₀ / 2 into a matched 50 Ω load.
        double matchedVoltage = testLevelVolt / 2;
        double powerBehindAttenuator = matchedVoltage * matchedVoltage / AmplifierImpedanceOhm;
        double carrierPower = powerBehindAttenuator * Decibel.ToPowerRatio(attenuatorDb);
        double peakEnvelopePower = carrierPower * AmplitudeModulation.PeakEnvelopePowerFactor(modulationDepth);

        return new ConductedImmunityPower
        {
            CalibrationVoltageVolt = testLevelVolt / 6,
            CarrierPowerWatt = carrierPower,
            PeakEnvelopePowerWatt = peakEnvelopePower,
            AveragePowerWatt = carrierPower * AmplitudeModulation.AveragePowerFactor(modulationDepth),
            RequiredAmplifierPowerWatt = peakEnvelopePower * Decibel.ToPowerRatio(marginDb),
        };
    }

    // ---------- The real EUT ----------
    //
    // The standard assumes an EUT with 150 Ω, but a real EUT has its own common-mode impedance.
    // The generator is not readjusted, so the source with U₀ behind 150 Ω and the EUT form a
    // voltage divider. A low impedance gets less voltage, but more current.

    public static double EutVoltageVolt(double testLevelVolt, double eutImpedanceOhm)
    {
        return EutCurrentAmpere(testLevelVolt, eutImpedanceOhm) * eutImpedanceOhm;
    }

    /// <summary>
    /// The current into the EUT, I = U₀ / (150 Ω + Z). It is highest for a short, U₀ / 150 Ω.
    /// </summary>
    public static double EutCurrentAmpere(double testLevelVolt, double eutImpedanceOhm)
    {
        Guard.Positive(testLevelVolt);
        Guard.NotNegative(eutImpedanceOhm);

        return testLevelVolt / (SourceImpedanceOhm + eutImpedanceOhm);
    }

    /// <summary>
    /// The power in the EUT. It is highest for an EUT with 150 Ω, which matches the source.
    /// </summary>
    public static double EutPowerWatt(double testLevelVolt, double eutImpedanceOhm)
    {
        double current = EutCurrentAmpere(testLevelVolt, eutImpedanceOhm);
        return current * current * eutImpedanceOhm;
    }
}
