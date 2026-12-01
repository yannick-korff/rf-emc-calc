namespace RfCalc.Core;

/// <summary>
/// Describes a mismatch between a line and its load. VSWR, return loss and the
/// magnitude of the reflection coefficient |Γ| are three ways to state the same thing,
/// so one of them is enough to calculate all others.
/// </summary>
/// <remarks>
/// |Γ| is the ratio of the reflected to the incident wave amplitude. It is 0 for a perfect
/// match and 1 for total reflection, for example at an open or shorted line end.
/// All other values are calculated from |Γ|:
/// VSWR = (1 + |Γ|) / (1 − |Γ|), return loss = −20·lg|Γ|, mismatch loss = −10·lg(1 − |Γ|²).
/// For a perfect match, the return loss is infinite. For total reflection, the VSWR and
/// the mismatch loss are infinite. Both cases are valid and are returned as infinity.
/// </remarks>
public sealed class ReflectionCoefficient
{
    private ReflectionCoefficient(double magnitude)
    {
        Magnitude = magnitude;
    }

    /// <summary>
    /// The magnitude of the reflection coefficient |Γ|, between 0 and 1.
    /// </summary>
    public double Magnitude { get; }

    public double Vswr => (1 + Magnitude) / (1 - Magnitude);

    public double ReturnLossDb => -20 * Math.Log10(Magnitude);

    /// <summary>
    /// The part of the incident power that is reflected, between 0 and 1.
    /// </summary>
    public double ReflectedPowerFraction => Magnitude * Magnitude;

    /// <summary>
    /// The loss caused by the reflected power, which does not reach the load.
    /// </summary>
    public double MismatchLossDb => -10 * Math.Log10(1 - ReflectedPowerFraction);

    public static bool IsValidMagnitude(double magnitude)
    {
        return double.IsFinite(magnitude) && magnitude >= 0 && magnitude <= 1;
    }

    public static bool IsValidVswr(double vswr)
    {
        return double.IsFinite(vswr) && vswr >= 1;
    }

    public static bool IsValidReturnLoss(double returnLossDb)
    {
        return double.IsFinite(returnLossDb) && returnLossDb >= 0;
    }

    public static ReflectionCoefficient FromMagnitude(double magnitude)
    {
        if (!IsValidMagnitude(magnitude))
        {
            throw new ArgumentOutOfRangeException(nameof(magnitude), magnitude, "|Γ| must be between 0 and 1.");
        }

        return new ReflectionCoefficient(magnitude);
    }

    public static ReflectionCoefficient FromVswr(double vswr)
    {
        if (!IsValidVswr(vswr))
        {
            throw new ArgumentOutOfRangeException(nameof(vswr), vswr, "The VSWR must be at least 1.");
        }

        return new ReflectionCoefficient((vswr - 1) / (vswr + 1));
    }

    public static ReflectionCoefficient FromReturnLoss(double returnLossDb)
    {
        if (!IsValidReturnLoss(returnLossDb))
        {
            throw new ArgumentOutOfRangeException(nameof(returnLossDb), returnLossDb, "The return loss must be at least 0 dB.");
        }

        return new ReflectionCoefficient(Decibel.ToAmplitudeRatio(-returnLossDb));
    }
}
