using System.Numerics;

namespace RfCalc.Core;

/// <summary>
/// Designs LC ladder filters with Butterworth or Chebyshev response from the normalized
/// low-pass prototype values g₁ … gₙ, and calculates their attenuation.
/// </summary>
/// <remarks>
/// The ladder starts with a shunt or a series branch at the source and then alternates between series and shunt.
/// The prototype values g are scaled to the impedance Z₀ and the frequency, as in Pozar,
/// Microwave Engineering, chapters 8.3 and 8.4. With ω = 2π·f and the fractional bandwidth Δ = B / f₀:
///
/// Low-pass: shunt C = g / (Z₀·ω), series L = g·Z₀ / ω.
/// High-pass: shunt L = Z₀ / (g·ω), series C = 1 / (g·Z₀·ω).
/// Band-pass: every L of the low-pass becomes a series resonator with L = g·Z₀ / (Δ·ω₀) and
/// C = Δ / (g·Z₀·ω₀), every C a parallel resonator with L = Δ·Z₀ / (g·ω₀) and C = g / (Δ·Z₀·ω₀).
/// Band-stop: every L becomes a parallel resonator with L = g·Δ·Z₀ / ω₀ and C = 1 / (g·Δ·Z₀·ω₀),
/// every C a series resonator with L = Z₀ / (g·Δ·ω₀) and C = g·Δ / (Z₀·ω₀).
///
/// All resonators are tuned to the center frequency f₀. A Chebyshev filter of even order needs
/// a load resistance that differs from the source resistance.
/// </remarks>
public static class LadderFilter
{
    public const int MaximumOrder = 10;

    public static bool IsValidOrder(int order)
    {
        return order >= 1 && order <= MaximumOrder;
    }

    public static bool IsBandFilter(FilterType type)
    {
        return type == FilterType.BandPass || type == FilterType.BandStop;
    }

    /// <summary>
    /// The edges f₁ and f₂ of the band of a band-pass or band-stop. They lie symmetric to the center f₀
    /// on a log scale, so f₁ · f₂ = f₀², and they are the bandwidth apart: f₂ − f₁ = B.
    /// </summary>
    public static (double LowerHz, double UpperHz) BandEdgesHz(double centerFrequencyHz, double bandwidthHz)
    {
        Guard.Positive(centerFrequencyHz);
        Guard.Positive(bandwidthHz);

        // From f₁ · (f₁ + B) = f₀², the positive solution of the quadratic equation.
        double lowerHz = Math.Sqrt(bandwidthHz * bandwidthHz / 4 + centerFrequencyHz * centerFrequencyHz) - bandwidthHz / 2;
        return (lowerHz, lowerHz + bandwidthHz);
    }

    /// <summary>
    /// The normalized prototype values g₁ … gₙ₊₁. The last value is the normalized load.
    /// </summary>
    public static IReadOnlyList<double> PrototypeValues(FilterResponse response, int order, double rippleDb)
    {
        CheckOrder(order);

        return response == FilterResponse.Butterworth
            ? ButterworthValues(order)
            : ChebyshevValues(order, rippleDb);
    }

    public static LadderFilterDesign Design(LadderFilterSpec spec)
    {
        Guard.Positive(spec.FrequencyHz);
        Guard.Positive(spec.ImpedanceOhm);

        if (IsBandFilter(spec.Type))
        {
            Guard.Positive(spec.BandwidthHz);
        }

        IReadOnlyList<double> g = PrototypeValues(spec.Response, spec.Order, spec.RippleDb);
        var branches = new List<LadderBranch>();

        bool startsWithShunt = spec.FirstElement == ElementPosition.Shunt;

        for (int index = 0; index < spec.Order; index++)
        {
            // The first branch (g₁) is at the source, then series and shunt alternate.
            // In the low-pass prototype, a shunt branch is a capacitor and a series branch an inductor.
            bool isFirstKind = index % 2 == 0;
            bool isShunt = isFirstKind == startsWithShunt;
            branches.Add(isShunt ? ShuntBranch(spec, g[index]) : SeriesBranch(spec, g[index]));
        }

        // gₙ₊₁ is a resistance if the last branch is a shunt branch, and a conductance if it is a series branch.
        double normalizedLoad = g[spec.Order];
        bool lastIsShunt = branches[^1].Position == ElementPosition.Shunt;
        double loadResistance = lastIsShunt ? normalizedLoad * spec.ImpedanceOhm : spec.ImpedanceOhm / normalizedLoad;

        return new LadderFilterDesign(branches, spec.ImpedanceOhm, loadResistance);
    }

    /// <summary>
    /// Maps a frequency onto the frequency axis of the low-pass prototype, where the corner is 1.
    /// Every filter type then has the same formula for its attenuation.
    /// </summary>
    /// <remarks>
    /// Low-pass: Ω = f / f_c. High-pass: Ω = f_c / f.
    /// Band-pass: Ω = (f / f₀ − f₀ / f) / Δ. Band-stop: Ω = Δ / (f / f₀ − f₀ / f).
    /// The bandwidth is only used for band-pass and band-stop.
    /// </remarks>
    public static double NormalizedFrequency(FilterType type, double frequencyHz, double cornerOrCenterHz, double bandwidthHz)
    {
        Guard.Positive(frequencyHz);
        Guard.Positive(cornerOrCenterHz);

        double ratio = frequencyHz / cornerOrCenterHz;

        switch (type)
        {
            case FilterType.LowPass:
                return ratio;

            case FilterType.HighPass:
                return 1 / ratio;

            default:
                Guard.Positive(bandwidthHz);
                double fractionalBandwidth = bandwidthHz / cornerOrCenterHz;
                double detuning = Math.Abs(ratio - 1 / ratio);

                return type == FilterType.BandPass
                    ? detuning / fractionalBandwidth
                    : fractionalBandwidth / detuning;
        }
    }

    /// <summary>
    /// The attenuation of the ideal response, from its formula:
    /// Butterworth A = 10·lg(1 + Ω^(2n)), Chebyshev A = 10·lg(1 + ε² · Tₙ²(Ω)).
    /// </summary>
    public static double IdealAttenuationDb(LadderFilterSpec spec, double frequencyHz)
    {
        CheckOrder(spec.Order);
        double normalizedFrequency = NormalizedFrequency(spec.Type, frequencyHz, spec.FrequencyHz, spec.BandwidthHz);

        return PrototypeAttenuationDb(spec.Response, spec.Order, spec.RippleDb, normalizedFrequency);
    }

    /// <summary>
    /// The smallest order that reaches the attenuation at the normalized frequency, or null if
    /// even the maximum order is not enough or the frequency lies in the passband (Ω ≤ 1).
    /// Exactly at the center of a band-stop, Ω is infinite, so the first order is enough.
    /// </summary>
    /// <remarks>
    /// Butterworth: n ≥ lg(10^(A/10) − 1) / (2·lg Ω).
    /// Chebyshev: n ≥ arcosh(√((10^(A/10) − 1) / ε²)) / arcosh Ω.
    /// </remarks>
    public static int? RequiredOrder(FilterResponse response, double rippleDb, double normalizedFrequency, double attenuationDb)
    {
        Guard.Positive(attenuationDb);

        if (double.IsPositiveInfinity(normalizedFrequency))
        {
            return 1;
        }

        if (double.IsNaN(normalizedFrequency) || normalizedFrequency <= 1)
        {
            return null;
        }

        double powerRatio = Decibel.ToPowerRatio(attenuationDb) - 1;
        double neededOrder;

        if (response == FilterResponse.Butterworth)
        {
            neededOrder = Math.Log10(powerRatio) / (2 * Math.Log10(normalizedFrequency));
        }
        else
        {
            double epsilonSquared = Decibel.ToPowerRatio(rippleDb) - 1;
            neededOrder = Math.Acosh(Math.Sqrt(powerRatio / epsilonSquared)) / Math.Acosh(normalizedFrequency);
        }

        // Less attenuation than the Chebyshev ripple gives no real number, but then the first order is enough anyway.
        if (double.IsNaN(neededOrder) || neededOrder <= 1)
        {
            return 1;
        }

        return neededOrder <= MaximumOrder ? (int)Math.Ceiling(neededOrder) : null;
    }

    /// <summary>
    /// The attenuation of the real ladder between its source and load resistance, as the
    /// transducer loss: how much less power reaches the load than the source could deliver.
    /// For the exact values, it equals <see cref="IdealAttenuationDb"/>.
    /// </summary>
    /// <remarks>
    /// Every branch is a two-port with an ABCD matrix: a series impedance Z is [1, Z; 0, 1],
    /// a shunt admittance Y is [1, 0; Y, 1]. The ladder is the product of all matrices.
    /// </remarks>
    public static double AttenuationDb(LadderFilterDesign design, double frequencyHz)
    {
        Guard.Positive(frequencyHz);

        Complex a = 1, b = 0, c = 0, d = 1;

        foreach (LadderBranch branch in design.Branches)
        {
            if (branch.Position == ElementPosition.Series)
            {
                // [a, b; c, d] · [1, Z; 0, 1]
                Complex impedance = branch.Impedance(frequencyHz);
                (b, d) = (a * impedance + b, c * impedance + d);
            }
            else
            {
                // [a, b; c, d] · [1, 0; Y, 1]
                Complex admittance = branch.Admittance(frequencyHz);
                (a, c) = (a + b * admittance, c + d * admittance);
            }
        }

        double source = design.SourceResistanceOhm;
        double load = design.LoadResistanceOhm;

        // Source voltage divided by load voltage, then the transducer loss |Vs / VL|² · R_L / (4 · R_S).
        Complex voltageRatio = a + b / load + c * source + d * source / load;
        double magnitudeSquared = voltageRatio.Magnitude * voltageRatio.Magnitude;

        // Exactly at the resonance of a band-stop, an ideal resonator is a perfect open or short.
        // The calculation then divides by zero, and the attenuation really is infinite.
        if (double.IsNaN(magnitudeSquared) || double.IsInfinity(magnitudeSquared))
        {
            return double.PositiveInfinity;
        }

        return Decibel.FromPowerRatio(magnitudeSquared * load / (4 * source));
    }

    // ---------- Prototype ----------

    private static double PrototypeAttenuationDb(FilterResponse response, int order, double rippleDb, double normalizedFrequency)
    {
        // Exactly at the center of a band-stop, Ω is infinite, and so is the attenuation.
        if (double.IsInfinity(normalizedFrequency))
        {
            return double.PositiveInfinity;
        }

        if (response == FilterResponse.Butterworth)
        {
            return Decibel.FromPowerRatio(1 + Math.Pow(normalizedFrequency, 2 * order));
        }

        double epsilonSquared = Decibel.ToPowerRatio(rippleDb) - 1;
        double chebyshev = ChebyshevPolynomial(order, normalizedFrequency);

        return Decibel.FromPowerRatio(1 + epsilonSquared * chebyshev * chebyshev);
    }

    /// <summary>
    /// gₖ = 2 · sin((2k − 1)·π / 2n), and the load is 1.
    /// </summary>
    private static List<double> ButterworthValues(int order)
    {
        var values = new List<double>();

        for (int k = 1; k <= order; k++)
        {
            values.Add(2 * Math.Sin((2 * k - 1) * Math.PI / (2 * order)));
        }

        values.Add(1);
        return values;
    }

    private static List<double> ChebyshevValues(int order, double rippleDb)
    {
        Guard.Positive(rippleDb);

        double beta = Math.Log(1 / Math.Tanh(rippleDb / (40 / Math.Log(10))));
        double gamma = Math.Sinh(beta / (2 * order));

        double A(int k) => Math.Sin((2 * k - 1) * Math.PI / (2 * order));
        double B(int k) => gamma * gamma + Math.Pow(Math.Sin(k * Math.PI / order), 2);

        var values = new List<double> { 2 * A(1) / gamma };

        for (int k = 2; k <= order; k++)
        {
            values.Add(4 * A(k - 1) * A(k) / (B(k - 1) * values[k - 2]));
        }

        // An even order has the full ripple loss at DC, because Tₙ(0) = ±1. At DC, the lossless ladder is a
        // direct connection, so this loss can only come from a load that differs from the source.
        double load = order % 2 == 1 ? 1 : Math.Pow(1 / Math.Tanh(beta / 4), 2);
        values.Add(load);

        return values;
    }

    /// <summary>
    /// Tₙ(x) = cos(n · arccos x) inside the passband and cosh(n · arcosh x) outside of it.
    /// </summary>
    private static double ChebyshevPolynomial(int order, double x)
    {
        return Math.Abs(x) <= 1
            ? Math.Cos(order * Math.Acos(x))
            : Math.Cosh(order * Math.Acosh(Math.Abs(x)));
    }

    // ---------- Scaling the prototype ----------

    /// <summary>
    /// A shunt branch, which is a capacitor in the low-pass prototype.
    /// </summary>
    private static LadderBranch ShuntBranch(LadderFilterSpec spec, double g)
    {
        double z = spec.ImpedanceOhm;
        double omega = 2 * Math.PI * spec.FrequencyHz;
        double delta = spec.BandwidthHz / spec.FrequencyHz;

        return spec.Type switch
        {
            FilterType.LowPass => new LadderBranch(ElementPosition.Shunt, BranchKind.Capacitor, 0, g / (z * omega)),
            FilterType.HighPass => new LadderBranch(ElementPosition.Shunt, BranchKind.Inductor, z / (g * omega), 0),
            FilterType.BandPass => new LadderBranch(ElementPosition.Shunt, BranchKind.ParallelResonator, delta * z / (g * omega), g / (delta * z * omega)),
            _ => new LadderBranch(ElementPosition.Shunt, BranchKind.SeriesResonator, z / (g * delta * omega), g * delta / (z * omega)),
        };
    }

    /// <summary>
    /// A series branch, which is an inductor in the low-pass prototype.
    /// </summary>
    private static LadderBranch SeriesBranch(LadderFilterSpec spec, double g)
    {
        double z = spec.ImpedanceOhm;
        double omega = 2 * Math.PI * spec.FrequencyHz;
        double delta = spec.BandwidthHz / spec.FrequencyHz;

        return spec.Type switch
        {
            FilterType.LowPass => new LadderBranch(ElementPosition.Series, BranchKind.Inductor, g * z / omega, 0),
            FilterType.HighPass => new LadderBranch(ElementPosition.Series, BranchKind.Capacitor, 0, 1 / (g * z * omega)),
            FilterType.BandPass => new LadderBranch(ElementPosition.Series, BranchKind.SeriesResonator, g * z / (delta * omega), delta / (g * z * omega)),
            _ => new LadderBranch(ElementPosition.Series, BranchKind.ParallelResonator, g * delta * z / omega, 1 / (g * delta * z * omega)),
        };
    }

    private static void CheckOrder(int order)
    {
        if (!IsValidOrder(order))
        {
            throw new ArgumentOutOfRangeException(nameof(order), order, $"The order must be between 1 and {MaximumOrder}.");
        }
    }
}
