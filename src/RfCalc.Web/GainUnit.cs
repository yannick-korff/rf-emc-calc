using RfCalc.Core;

namespace RfCalc.Web;

/// <summary>
/// The units of an antenna gain in the select boxes: dBi refers to an isotropic radiator,
/// dBd to a half-wave dipole. Every card with an antenna gain offers both.
/// </summary>
public static class GainUnit
{
    public const string Dbi = "dBi";
    public const string Dbd = "dBd";

    public static IReadOnlyList<string> All { get; } = [Dbi, Dbd];

    /// <summary>
    /// The formulas work with dBi, so a gain in dBd is converted first.
    /// </summary>
    public static double ToDbi(double gain, string unit)
    {
        return unit == Dbd ? AntennaGain.DbdToDbi(gain) : gain;
    }
}
