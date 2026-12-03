using System.Numerics;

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

    /// <summary>
    /// The limits of the power at the load between two mismatched ports, for example a source and a load,
    /// relative to the power with a matched source: −20·lg(1 + |Γ₁|·|Γ₂|) and −20·lg(1 − |Γ₁|·|Γ₂|).
    /// </summary>
    /// <remarks>
    /// The wave reflected at the load is reflected again at the source and adds to the forward wave
    /// with an unknown phase. The wave at the load is the forward wave divided by 1 − Γ₁·Γ₂ (Pozar,
    /// Microwave Engineering, chapter 2), so the power lies between 1 / (1 + p)² and 1 / (1 − p)².
    /// Example: VSWR 1.5 and VSWR 2 give −0.56 dB to +0.60 dB.
    ///
    /// Application notes on power measurement often write 20·lg(1 ± p). That is the range of |1 − Γ₁·Γ₂|²
    /// itself, which is in the denominator of the power, so its limits are the other way round.
    /// </remarks>
    public static (double LowDb, double HighDb) MismatchUncertaintyDb(ReflectionCoefficient first, ReflectionCoefficient second)
    {
        double product = first.Magnitude * second.Magnitude;

        return (-Decibel.FromAmplitudeRatio(1 + product), -Decibel.FromAmplitudeRatio(1 - product));
    }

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

    /// <summary>
    /// A passive load has no negative resistance. The reactance may be positive (inductive)
    /// or negative (capacitive).
    /// </summary>
    public static bool IsValidLoadResistance(double loadResistanceOhm)
    {
        return double.IsFinite(loadResistanceOhm) && loadResistanceOhm >= 0;
    }

    /// <summary>
    /// Calculates the mismatch of a load Z = R + jX on a line with the impedance Z₀,
    /// with Γ = (Z − Z₀) / (Z + Z₀).
    /// </summary>
    /// <remarks>
    /// For a purely resistive load, this is the same as VSWR = Z / Z₀ or Z₀ / Z,
    /// whichever is greater. A load with the right resistance but a reactance is still
    /// mismatched, for example 50 + j25 Ω on 50 Ω gives a VSWR of about 1.64.
    /// </remarks>
    public static ReflectionCoefficient FromLoadImpedance(
        double loadResistanceOhm,
        double loadReactanceOhm,
        double lineImpedanceOhm)
    {
        Complex reflection = ComplexFromLoadImpedance(loadResistanceOhm, loadReactanceOhm, lineImpedanceOhm);

        // For a pure reactance, |Γ| is exactly 1 in theory, but rounding can give 1.0000000000000002.
        double magnitude = Math.Min(reflection.Magnitude, 1);

        return new ReflectionCoefficient(magnitude);
    }

    /// <summary>
    /// The complex reflection coefficient Γ = (Z − Z₀) / (Z + Z₀) with magnitude and angle.
    /// </summary>
    /// <remarks>
    /// VSWR and return loss only need the magnitude. The angle is needed for the Smith chart:
    /// an inductive load lies in the upper half, a capacitive load in the lower half,
    /// and a purely resistive load on the horizontal axis.
    /// </remarks>
    public static Complex ComplexFromLoadImpedance(
        double loadResistanceOhm,
        double loadReactanceOhm,
        double lineImpedanceOhm)
    {
        if (!IsValidLoadResistance(loadResistanceOhm))
        {
            throw new ArgumentOutOfRangeException(nameof(loadResistanceOhm), loadResistanceOhm, "The load resistance must be at least 0 Ω.");
        }

        Guard.Finite(loadReactanceOhm);
        Guard.Positive(lineImpedanceOhm);

        var loadImpedance = new Complex(loadResistanceOhm, loadReactanceOhm);
        Complex reflection = (loadImpedance - lineImpedanceOhm) / (loadImpedance + lineImpedanceOhm);

        // Values near the limit of double, like 1e308 Ω, overflow in the division.
        if (double.IsNaN(reflection.Magnitude))
        {
            throw new ArgumentOutOfRangeException(nameof(loadResistanceOhm), loadResistanceOhm, "The load impedance is too large to calculate.");
        }

        return reflection;
    }
}
