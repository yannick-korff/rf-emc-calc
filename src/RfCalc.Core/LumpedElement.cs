namespace RfCalc.Core;

public enum ElementKind
{
    Inductor,
    Capacitor,
}

/// <summary>
/// An inductor or a capacitor with its value in henry or farad, calculated from a reactance
/// or a susceptance at a given frequency.
/// </summary>
/// <remarks>
/// A series element with a positive reactance is an inductor, L = X / ω, and with a negative
/// reactance a capacitor, C = −1 / (ω·X). For a shunt element, it is the other way round:
/// a positive susceptance is a capacitor, C = B / ω, and a negative one an inductor, L = −1 / (ω·B).
/// </remarks>
public sealed class LumpedElement
{
    private LumpedElement(ElementKind kind, double value)
    {
        Kind = kind;
        Value = value;
    }

    public ElementKind Kind { get; }

    /// <summary>
    /// The inductance in henry or the capacitance in farad.
    /// </summary>
    public double Value { get; }

    public string Unit => Kind == ElementKind.Inductor ? "H" : "F";

    /// <summary>
    /// Returns null if the reactance is 0, because then no element is needed.
    /// </summary>
    public static LumpedElement? ForSeriesReactance(double reactanceOhm, double frequencyHz)
    {
        Guard.Finite(reactanceOhm);
        double angularFrequency = AngularFrequency(frequencyHz);

        if (reactanceOhm == 0)
        {
            return null;
        }

        return reactanceOhm > 0
            ? new LumpedElement(ElementKind.Inductor, reactanceOhm / angularFrequency)
            : new LumpedElement(ElementKind.Capacitor, -1 / (angularFrequency * reactanceOhm));
    }

    /// <summary>
    /// Returns null if the susceptance is 0, because then no element is needed.
    /// </summary>
    public static LumpedElement? ForShuntSusceptance(double susceptanceSiemens, double frequencyHz)
    {
        Guard.Finite(susceptanceSiemens);
        double angularFrequency = AngularFrequency(frequencyHz);

        if (susceptanceSiemens == 0)
        {
            return null;
        }

        return susceptanceSiemens > 0
            ? new LumpedElement(ElementKind.Capacitor, susceptanceSiemens / angularFrequency)
            : new LumpedElement(ElementKind.Inductor, -1 / (angularFrequency * susceptanceSiemens));
    }

    private static double AngularFrequency(double frequencyHz)
    {
        Guard.Positive(frequencyHz);
        return 2 * Math.PI * frequencyHz;
    }
}
