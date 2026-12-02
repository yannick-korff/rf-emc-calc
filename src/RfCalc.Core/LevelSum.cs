namespace RfCalc.Core;

/// <summary>
/// Adds and subtracts levels in dB, for example two signals or a signal and the noise floor.
/// </summary>
/// <remarks>
/// Levels in dB cannot be added directly. For uncorrelated signals like noise, the powers add,
/// so 0 dBm + 0 dBm = 3 dBm. For coherent signals in phase, the amplitudes add, so the sum can be
/// up to 6 dB above each signal. All levels must be in the same unit, for example dBm or dBµV.
///
/// The formulas are written relative to the larger level, so even levels like 3000 dBm do not
/// overflow: L = L_max + 10·lg(1 + 10^((L_min − L_max) / 10)).
/// </remarks>
public static class LevelSum
{
    /// <summary>
    /// The sum of two uncorrelated signals, for example a signal and noise. The powers add.
    /// </summary>
    public static double UncorrelatedDb(double firstDb, double secondDb)
    {
        Guard.Finite(firstDb);
        Guard.Finite(secondDb);

        double larger = Math.Max(firstDb, secondDb);
        double smaller = Math.Min(firstDb, secondDb);

        return larger + Decibel.FromPowerRatio(1 + Decibel.ToPowerRatio(smaller - larger));
    }

    /// <summary>
    /// The sum of two coherent signals in phase, which is the worst case. The amplitudes add.
    /// </summary>
    public static double InPhaseDb(double firstDb, double secondDb)
    {
        Guard.Finite(firstDb);
        Guard.Finite(secondDb);

        double larger = Math.Max(firstDb, secondDb);
        double smaller = Math.Min(firstDb, secondDb);

        return larger + Decibel.FromAmplitudeRatio(1 + Decibel.ToAmplitudeRatio(smaller - larger));
    }

    /// <summary>
    /// Noise can only be taken out of a reading that is above the noise.
    /// </summary>
    public static bool CanSubtract(double totalDb, double noiseDb)
    {
        return double.IsFinite(totalDb) && double.IsFinite(noiseDb) && totalDb > noiseDb;
    }

    /// <summary>
    /// The level of the signal alone, when the reading contains the signal and uncorrelated noise.
    /// A reading 3 dB above the noise is mostly noise: the signal alone is about 3 dB lower.
    /// </summary>
    public static double SubtractUncorrelatedDb(double totalDb, double noiseDb)
    {
        if (!CanSubtract(totalDb, noiseDb))
        {
            throw new ArgumentOutOfRangeException(nameof(totalDb), totalDb, "The total level must be above the noise level.");
        }

        return totalDb + Decibel.FromPowerRatio(1 - Decibel.ToPowerRatio(noiseDb - totalDb));
    }
}
