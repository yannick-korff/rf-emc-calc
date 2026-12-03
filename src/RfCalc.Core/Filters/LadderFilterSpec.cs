namespace RfCalc.Core;

/// <summary>
/// What a ladder filter should do. For a low-pass and a high-pass, the frequency is the corner.
/// For a band-pass and a band-stop, it is the center frequency, and the bandwidth is the width
/// of the passband or stopband.
/// </summary>
/// <remarks>
/// The first element at the source is a shunt element by default. A series element first gives the
/// dual circuit with the same response. For an odd order, a low-pass then has one more inductor instead of
/// one more capacitor. For an even order, both have the same number.
/// </remarks>
public sealed record LadderFilterSpec(
    FilterResponse Response,
    FilterType Type,
    int Order,
    double FrequencyHz,
    double BandwidthHz,
    double ImpedanceOhm,
    double RippleDb,
    ElementPosition FirstElement = ElementPosition.Shunt);

/// <summary>
/// The branches of a ladder filter from the source to the load, and the load resistance it is designed for.
/// </summary>
public sealed class LadderFilterDesign
{
    public LadderFilterDesign(IReadOnlyList<LadderBranch> branches, double sourceResistanceOhm, double loadResistanceOhm)
    {
        Branches = branches;
        SourceResistanceOhm = sourceResistanceOhm;
        LoadResistanceOhm = loadResistanceOhm;
    }

    public IReadOnlyList<LadderBranch> Branches { get; }

    public double SourceResistanceOhm { get; }

    /// <summary>
    /// Equal to the source resistance, except for a Chebyshev filter of even order.
    /// </summary>
    public double LoadResistanceOhm { get; }
}
