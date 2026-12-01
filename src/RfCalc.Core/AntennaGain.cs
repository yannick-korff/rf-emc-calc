namespace RfCalc.Core;

/// <summary>
/// Converts antenna gains between the two common references.
/// dBi refers to an isotropic radiator, dBd refers to a half-wave dipole.
/// A half-wave dipole has a gain of 2.15 dBi, so dBi = dBd + 2.15 applies.
/// </summary>
public static class AntennaGain
{
    public const double DipoleGainDbi = 2.15;

    public static double DbdToDbi(double gainDbd)
    {
        return gainDbd + DipoleGainDbi;
    }

    public static double DbiToDbd(double gainDbi)
    {
        return gainDbi - DipoleGainDbi;
    }
}
