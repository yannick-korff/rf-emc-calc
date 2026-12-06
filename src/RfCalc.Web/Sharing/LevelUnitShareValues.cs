using RfCalc.Core;

namespace RfCalc.Web.Sharing;

/// <summary>
/// Reads a level unit from a shared link. This is not part of ShareValues, because ShareValues is the same
/// in every calculator, and only RF EMC Calc has level units.
/// </summary>
public static class LevelUnitShareValues
{
    /// <summary>
    /// A level unit like "dBµV". Only the units that the select box of the card offers are allowed,
    /// for example only power units for a transmit power.
    /// </summary>
    public static string GetLevelUnit(this ShareValues values, string name, string fallback, IEnumerable<LevelUnit> units)
    {
        return values.GetOneOf(name, fallback, units.Select(unit => unit.Symbol));
    }
}
