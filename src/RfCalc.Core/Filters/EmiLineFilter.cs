namespace RfCalc.Core;

/// <summary>
/// Rough estimates for a mains EMI filter with a current-compensated choke, X and Y capacitors.
/// </summary>
/// <remarks>
/// Common-mode noise flows on L and N together and returns through the protective earth.
/// The choke has its full inductance L_CM for it, and both Y capacitors (L to PE and N to PE)
/// are in parallel, so f_CM = 1 / (2π·√(L_CM · 2·C_Y)).
///
/// Differential-mode noise flows between L and N. The mains current cancels in the core of the
/// choke, so only its leakage inductance, a few percent of L_CM, acts on it, together with the
/// X capacitor: f_DM = 1 / (2π·√(L_leak · C_X)). L_leak is the whole leakage inductance in the
/// differential-mode loop, so both windings together. A leakage per winding from a datasheet counts twice.
///
/// Above the corner, an LC low-pass falls with about 40 dB per decade. This is an idealized
/// estimate. In a real filter, the source and load impedances, the winding capacitance of the
/// choke and the ESL of the capacitors limit the attenuation, especially above a few MHz.
/// </remarks>
public static class EmiLineFilter
{
    /// <summary>
    /// An LC low-pass is of the second order, so it falls with 2 · 20 dB per decade.
    /// </summary>
    public const double SlopeDbPerDecade = 40;

    public static double CommonModeCornerHz(double commonModeInductanceHenry, double yCapacitanceFarad)
    {
        // Both Y capacitors are in parallel for common-mode noise.
        return Reactance.ResonanceFrequencyHz(commonModeInductanceHenry, 2 * yCapacitanceFarad);
    }

    public static double DifferentialModeCornerHz(double leakageInductanceHenry, double xCapacitanceFarad)
    {
        return Reactance.ResonanceFrequencyHz(leakageInductanceHenry, xCapacitanceFarad);
    }

    /// <summary>
    /// The idealized attenuation: 0 dB up to the corner, then 40 dB per decade.
    /// </summary>
    public static double ApproximateAttenuationDb(double cornerFrequencyHz, double frequencyHz)
    {
        Guard.Positive(cornerFrequencyHz);
        Guard.Positive(frequencyHz);

        if (frequencyHz <= cornerFrequencyHz)
        {
            return 0;
        }

        return SlopeDbPerDecade * Math.Log10(frequencyHz / cornerFrequencyHz);
    }

    /// <summary>
    /// The current through one Y capacitor to PE at the mains voltage: I = U · 2π·f · C_Y.
    /// It flows as leakage current through the protective earth, which safety standards limit.
    /// </summary>
    public static double LeakageCurrentAmpere(double mainsVoltageRmsVolt, double mainsFrequencyHz, double yCapacitanceFarad)
    {
        Guard.Positive(mainsVoltageRmsVolt);
        Guard.Positive(mainsFrequencyHz);
        Guard.Positive(yCapacitanceFarad);

        return mainsVoltageRmsVolt * 2 * Math.PI * mainsFrequencyHz * yCapacitanceFarad;
    }

    /// <summary>
    /// The largest discharge resistor across the X capacitors that brings the voltage from the
    /// mains peak down to the safe voltage within the given time: R = t / (C_X · ln(U_peak / U_safe)).
    /// </summary>
    /// <param name="totalXCapacitanceFarad">
    /// All X capacitance between L and N. The choke is a short circuit for the direct voltage,
    /// so X capacitors on both sides of it are in parallel and discharge together.
    /// </param>
    public static double MaximumDischargeResistanceOhm(
        double totalXCapacitanceFarad,
        double mainsVoltageRmsVolt,
        double safeVoltage,
        double dischargeTimeSecond)
    {
        Guard.Positive(totalXCapacitanceFarad);
        Guard.Positive(safeVoltage);
        Guard.Positive(dischargeTimeSecond);

        double peakVoltage = SineWave.PeakFromRms(mainsVoltageRmsVolt);

        if (safeVoltage >= peakVoltage)
        {
            throw new ArgumentOutOfRangeException(nameof(safeVoltage), safeVoltage, "The safe voltage must be below the mains peak voltage.");
        }

        return dischargeTimeSecond / (totalXCapacitanceFarad * Math.Log(peakVoltage / safeVoltage));
    }

    /// <summary>
    /// The power the discharge resistor takes all the time while the device is on the mains.
    /// </summary>
    public static double DischargeResistorPowerWatt(double mainsVoltageRmsVolt, double resistanceOhm)
    {
        Guard.Positive(mainsVoltageRmsVolt);
        Guard.Positive(resistanceOhm);

        return mainsVoltageRmsVolt * mainsVoltageRmsVolt / resistanceOhm;
    }
}
