namespace RfCalc.Core;

/// <summary>
/// Adds and subtracts levels in dB, for example two signals or a signal and the noise floor.
/// </summary>
/// <remarks>
/// Levels in dB cannot be added directly. For uncorrelated signals like noise, the powers add,
/// so 0 dBm + 0 dBm = 3 dBm. For coherent signals at the same frequency, the amplitudes add with their
/// phase, so the sum lies between full cancellation in antiphase and at most 6.02 dB above the larger
/// signal in phase, which is reached for two equal levels. All levels must be in the same unit, for example dBm or dBµV.
///
/// The formulas are written relative to the larger level, so even levels like 4000 dBm do not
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
    /// The sum of two coherent signals in phase, which is the highest possible sum. The amplitudes add.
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
    /// The sum of two coherent signals in antiphase, which is the lowest possible sum.
    /// The smaller amplitude is subtracted from the larger one. Two equal levels cancel completely,
    /// which gives −∞ dB.
    /// </summary>
    public static double AntiphaseDb(double firstDb, double secondDb)
    {
        Guard.Finite(firstDb);
        Guard.Finite(secondDb);

        double larger = Math.Max(firstDb, secondDb);
        double smaller = Math.Min(firstDb, secondDb);
        double remainingRatio = 1 - Decibel.ToAmplitudeRatio(smaller - larger);

        if (remainingRatio <= 0)
        {
            return double.NegativeInfinity;
        }

        return larger + Decibel.FromAmplitudeRatio(remainingRatio);
    }

    /// <summary>
    /// Noise can only be taken out of a reading that is above the noise.
    /// </summary>
    public static bool CanSubtract(double totalDb, double noiseDb)
    {
        if (!double.IsFinite(totalDb) || !double.IsFinite(noiseDb) || totalDb <= noiseDb)
        {
            return false;
        }

        // A reading only a tiny bit above the noise leaves a signal power that rounds to zero.
        return 1 - Decibel.ToPowerRatio(noiseDb - totalDb) > 0;
    }

    /// <summary>
    /// The level of the signal alone, when the reading contains the signal and uncorrelated noise.
    /// A reading 3 dB above the noise is half noise: the signal alone is 3.02 dB lower.
    /// Both levels must be RMS readings in the same bandwidth.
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
