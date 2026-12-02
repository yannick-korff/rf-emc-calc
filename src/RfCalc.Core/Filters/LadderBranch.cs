using System.Numerics;

namespace RfCalc.Core;

public enum ElementPosition
{
    Series,
    Shunt,
}

/// <summary>
/// What sits at one position of the ladder: a single inductor or capacitor for low-pass and
/// high-pass, or an L and a C together for band-pass and band-stop.
/// </summary>
public enum BranchKind
{
    Inductor,
    Capacitor,

    /// <summary>
    /// L and C in series. Its impedance is lowest at the resonance.
    /// </summary>
    SeriesResonator,

    /// <summary>
    /// L and C in parallel. Its impedance is highest at the resonance.
    /// </summary>
    ParallelResonator,
}

/// <summary>
/// One position of a ladder filter, in series or to ground.
/// </summary>
public sealed class LadderBranch
{
    public LadderBranch(ElementPosition position, BranchKind kind, double inductanceHenry, double capacitanceFarad)
    {
        Position = position;
        Kind = kind;
        InductanceHenry = inductanceHenry;
        CapacitanceFarad = capacitanceFarad;
    }

    public ElementPosition Position { get; }

    public BranchKind Kind { get; }

    /// <summary>
    /// The inductance in henry. 0 for a single capacitor.
    /// </summary>
    public double InductanceHenry { get; }

    /// <summary>
    /// The capacitance in farad. 0 for a single inductor.
    /// </summary>
    public double CapacitanceFarad { get; }

    public bool HasInductor => Kind != BranchKind.Capacitor;

    public bool HasCapacitor => Kind != BranchKind.Inductor;

    /// <summary>
    /// The impedance, used for a series branch. A parallel resonator is calculated from its
    /// admittance, which stays finite at the resonance.
    /// </summary>
    public Complex Impedance(double frequencyHz)
    {
        return Kind == BranchKind.ParallelResonator
            ? 1 / Admittance(frequencyHz)
            : InductorImpedance(frequencyHz) + CapacitorImpedance(frequencyHz);
    }

    /// <summary>
    /// The admittance, used for a shunt branch. A series resonator is calculated from its
    /// impedance, which stays finite at the resonance.
    /// </summary>
    public Complex Admittance(double frequencyHz)
    {
        if (Kind == BranchKind.SeriesResonator)
        {
            return 1 / Impedance(frequencyHz);
        }

        double angularFrequency = 2 * Math.PI * frequencyHz;
        Complex inductorAdmittance = HasInductor ? new Complex(0, -1 / (angularFrequency * InductanceHenry)) : 0;
        Complex capacitorAdmittance = HasCapacitor ? new Complex(0, angularFrequency * CapacitanceFarad) : 0;

        return inductorAdmittance + capacitorAdmittance;
    }

    private Complex InductorImpedance(double frequencyHz)
    {
        return HasInductor ? new Complex(0, 2 * Math.PI * frequencyHz * InductanceHenry) : 0;
    }

    private Complex CapacitorImpedance(double frequencyHz)
    {
        return HasCapacitor ? new Complex(0, -1 / (2 * Math.PI * frequencyHz * CapacitanceFarad)) : 0;
    }
}
