namespace RfCalc.Web.Inputs;

/// <summary>
/// Reads the number inputs of a card and gives a message if one is not valid, always in the same words:
/// "The frequency must be a number greater than zero." A hint for the user can follow, for example
/// "Use 0 if there is no cable.".
/// </summary>
/// <remarks>
/// The message is given back as an out parameter, so a card can pass its own field:
/// if (!InputReader.TryReadPositive(text, "distance", out double distance, out errorMessage)) { return; }
/// </remarks>
public static class InputReader
{
    private const string RangeMessage = "The inputs are outside the range that can be calculated.";

    /// <summary>
    /// Any number, also zero or negative, for example a level in dB.
    /// </summary>
    public static bool TryReadNumber(string text, string name, out double value, out string? message, string? hint = null)
    {
        message = null;

        if (NumberFormatting.TryParse(text, out value))
        {
            return true;
        }

        message = WithHint($"The {name} must be a number.", hint);
        return false;
    }

    /// <summary>
    /// A number greater than zero, for example a distance in meters.
    /// </summary>
    public static bool TryReadPositive(string text, string name, out double value, out string? message, string? hint = null)
    {
        message = null;

        if (NumberFormatting.TryParsePositive(text, out value))
        {
            return true;
        }

        message = WithHint($"The {name} must be a number greater than zero.", hint);
        return false;
    }

    /// <summary>
    /// A number greater than zero in the selected unit, converted into the SI unit, for example
    /// 100 MHz into 1e8 Hz. A value like 1e308 GHz becomes infinite in Hz and cannot be calculated,
    /// so it gives the range message instead.
    /// </summary>
    public static bool TryReadPositive(
        string text, string unitSymbol, UnitOption[] units, string name, out double siValue, out string? message, string? hint = null)
    {
        siValue = 0;

        if (!TryReadPositive(text, name, out double value, out message, hint))
        {
            return false;
        }

        siValue = UnitOption.ToSi(value, unitSymbol, units);

        if (!double.IsFinite(siValue) || siValue <= 0)
        {
            message = RangeMessage;
            return false;
        }

        return true;
    }

    private static string WithHint(string message, string? hint)
    {
        return hint is null ? message : $"{message} {hint}";
    }
}
