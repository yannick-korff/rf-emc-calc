namespace RfCalc.Core;

/// <summary>
/// Converts the reading of an EMI receiver into the field strength at the antenna,
/// as it is done for radiated emission measurements.
/// </summary>
/// <remarks>
/// The receiver measures a voltage at its input. To get the field strength at the antenna,
/// everything between the antenna and the receiver is taken into account:
/// E [dBµV/m] = U [dBµV] + AF [dB/m] + cable loss [dB] + attenuator [dB] − preamplifier gain [dB].
/// Losses are added, because they reduce the reading. The preamplifier gain is subtracted,
/// because it increases the reading.
/// </remarks>
public static class EmissionMeasurement
{
    public static double FieldStrengthDbuVpm(
        double readingDbuV,
        double antennaFactorDbPerMeter,
        double cableLossDb,
        double attenuatorDb,
        double preampGainDb)
    {
        Guard.Finite(readingDbuV);
        Guard.Finite(antennaFactorDbPerMeter);
        Guard.Finite(cableLossDb);
        Guard.Finite(attenuatorDb);
        Guard.Finite(preampGainDb);

        return readingDbuV + antennaFactorDbPerMeter + cableLossDb + attenuatorDb - preampGainDb;
    }
}
