using System.Numerics;

namespace RfCalc.Core;

public enum FilterResponse
{
    /// <summary>
    /// Maximally flat in the passband. The corner frequency is the −3 dB point.
    /// </summary>
    Butterworth,

    /// <summary>
    /// A ripple in the passband for a steeper slope. The corner frequency is the end of the ripple band.
    /// </summary>
    Chebyshev,
}

public enum FilterType
{
    LowPass,
    HighPass,
}

public enum ElementPosition
{
    Series,
    Shunt,
}

/// <summary>
/// One inductor or capacitor of a ladder filter, in series or to ground.
/// </summary>
public sealed class LadderElement
{
    public LadderElement(ElementPosition position, ElementKind kind, double value)
    {
        Position = position;
        Kind = kind;
        Value = value;
    }

    public ElementPosition Position { get; }

    public ElementKind Kind { get; }

    /// <summary>
    /// The inductance in henry or the capacitance in farad.
    /// </summary>
    public double Value { get; }

    public string Unit => Kind == ElementKind.Inductor ? "H" : "F";

    public Complex Impedance(double frequencyHz)
    {
        double angularFrequency = 2 * Math.PI * frequencyHz;

        return Kind == ElementKind.Inductor
            ? new Complex(0, angularFrequency * Value)
            : new Complex(0, -1 / (angularFrequency * Value));
    }
}

/// <summary>
/// The elements of a ladder filter from the source to the load, and the load resistance it is designed for.
/// </summary>
public sealed class LadderFilterDesign
{
    public LadderFilterDesign(IReadOnlyList<LadderElement> elements, double sourceResistanceOhm, double loadResistanceOhm)
    {
        Elements = elements;
        SourceResistanceOhm = sourceResistanceOhm;
        LoadResistanceOhm = loadResistanceOhm;
    }

    public IReadOnlyList<LadderElement> Elements { get; }

    public double SourceResistanceOhm { get; }

    /// <summary>
    /// Equal to the source resistance, except for a Chebyshev filter of even order.
    /// </summary>
    public double LoadResistanceOhm { get; }
}

/// <summary>
/// Designs LC ladder filters with Butterworth or Chebyshev response from the normalized
/// prototype values g₁ … gₙ, and calculates their attenuation.
/// </summary>
/// <remarks>
/// The ladder starts with a shunt element at the source and then alternates between series and shunt.
/// For a low-pass, a shunt element is a capacitor C = g / (Z₀·ω_c) and a series element an inductor
/// L = g · Z₀ / ω_c. For a high-pass, the capacitors become inductors and the other way round:
/// shunt L = Z₀ / (g·ω_c), series C = 1 / (g · Z₀ · ω_c).
///
/// The prototype values follow Pozar, Microwave Engineering, chapter 8.3. A Chebyshev filter of
/// even order needs a load resistance that differs from the source resistance.
/// </remarks>
public static class LadderFilter
{
    public const int MaximumOrder = 10;

    public static bool IsValidOrder(int order)
    {
        return order >= 1 && order <= MaximumOrder;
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

    public static LadderFilterDesign Design(
        FilterResponse response,
        FilterType type,
        int order,
        double cornerFrequencyHz,
        double impedanceOhm,
        double rippleDb)
    {
        Guard.Positive(cornerFrequencyHz);
        Guard.Positive(impedanceOhm);

        IReadOnlyList<double> g = PrototypeValues(response, order, rippleDb);
        double angularFrequency = 2 * Math.PI * cornerFrequencyHz;
        var elements = new List<LadderElement>();

        for (int index = 0; index < order; index++)
        {
            // The first element (g₁) is a shunt element, then series and shunt alternate.
            bool isShunt = index % 2 == 0;
            elements.Add(isShunt
                ? ShuntElement(type, g[index], impedanceOhm, angularFrequency)
                : SeriesElement(type, g[index], impedanceOhm, angularFrequency));
        }

        // gₙ₊₁ is a resistance if the last element is a shunt element, and a conductance if it is a series element.
        double normalizedLoad = g[order];
        bool lastIsShunt = (order - 1) % 2 == 0;
        double loadResistance = lastIsShunt ? normalizedLoad * impedanceOhm : impedanceOhm / normalizedLoad;

        return new LadderFilterDesign(elements, impedanceOhm, loadResistance);
    }

    /// <summary>
    /// The attenuation of the ideal response, from its formula:
    /// Butterworth A = 10·lg(1 + Ω^(2n)), Chebyshev A = 10·lg(1 + ε² · Tₙ²(Ω)),
    /// with Ω = f / f_c for a low-pass and Ω = f_c / f for a high-pass.
    /// </summary>
    public static double IdealAttenuationDb(
        FilterResponse response,
        FilterType type,
        int order,
        double rippleDb,
        double frequencyHz,
        double cornerFrequencyHz)
    {
        CheckOrder(order);
        Guard.Positive(frequencyHz);
        Guard.Positive(cornerFrequencyHz);

        double normalizedFrequency = type == FilterType.LowPass
            ? frequencyHz / cornerFrequencyHz
            : cornerFrequencyHz / frequencyHz;

        if (response == FilterResponse.Butterworth)
        {
            return Decibel.FromPowerRatio(1 + Math.Pow(normalizedFrequency, 2 * order));
        }

        double epsilonSquared = Decibel.ToPowerRatio(rippleDb) - 1;
        double chebyshev = ChebyshevPolynomial(order, normalizedFrequency);

        return Decibel.FromPowerRatio(1 + epsilonSquared * chebyshev * chebyshev);
    }

    /// <summary>
    /// The attenuation of the real ladder between its source and load resistance, as the
    /// transducer loss: how much less power reaches the load than the source could deliver.
    /// For the exact element values, it equals <see cref="IdealAttenuationDb"/>.
    /// </summary>
    /// <remarks>
    /// Every element is a two-port with an ABCD matrix: a series impedance Z is [1, Z; 0, 1],
    /// a shunt admittance Y is [1, 0; Y, 1]. The ladder is the product of all matrices.
    /// </remarks>
    public static double AttenuationDb(LadderFilterDesign design, double frequencyHz)
    {
        Guard.Positive(frequencyHz);

        Complex a = 1, b = 0, c = 0, d = 1;

        foreach (LadderElement element in design.Elements)
        {
            Complex impedance = element.Impedance(frequencyHz);

            if (element.Position == ElementPosition.Series)
            {
                // [a, b; c, d] · [1, Z; 0, 1]
                (b, d) = (a * impedance + b, c * impedance + d);
            }
            else
            {
                // [a, b; c, d] · [1, 0; Y, 1]
                Complex admittance = 1 / impedance;
                (a, c) = (a + b * admittance, c + d * admittance);
            }
        }

        double source = design.SourceResistanceOhm;
        double load = design.LoadResistanceOhm;

        // Source voltage divided by load voltage, then the transducer loss |Vs / VL|² · R_L / (4 · R_S).
        Complex voltageRatio = a + b / load + c * source + d * source / load;
        double magnitudeSquared = voltageRatio.Magnitude * voltageRatio.Magnitude;

        return Decibel.FromPowerRatio(magnitudeSquared * load / (4 * source));
    }

    // ---------- Prototype values ----------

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

        // An even order needs a different load, so the passband ripple stays symmetric.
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

    // ---------- Denormalizing ----------

    private static LadderElement ShuntElement(FilterType type, double g, double impedanceOhm, double angularFrequency)
    {
        return type == FilterType.LowPass
            ? new LadderElement(ElementPosition.Shunt, ElementKind.Capacitor, g / (impedanceOhm * angularFrequency))
            : new LadderElement(ElementPosition.Shunt, ElementKind.Inductor, impedanceOhm / (g * angularFrequency));
    }

    private static LadderElement SeriesElement(FilterType type, double g, double impedanceOhm, double angularFrequency)
    {
        return type == FilterType.LowPass
            ? new LadderElement(ElementPosition.Series, ElementKind.Inductor, g * impedanceOhm / angularFrequency)
            : new LadderElement(ElementPosition.Series, ElementKind.Capacitor, 1 / (g * impedanceOhm * angularFrequency));
    }

    private static void CheckOrder(int order)
    {
        if (!IsValidOrder(order))
        {
            throw new ArgumentOutOfRangeException(nameof(order), order, $"The order must be between 1 and {MaximumOrder}.");
        }
    }
}
