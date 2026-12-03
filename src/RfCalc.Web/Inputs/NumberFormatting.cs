using System.Globalization;

namespace RfCalc.Web.Inputs;

/// <summary>
/// Parses user input and formats results for display.
/// The user interface is in English, so results are always shown with a decimal point.
/// </summary>
public static class NumberFormatting
{
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

    /// <summary>
    /// Parses a number. Both "1.5" and "1,5" are accepted, because a decimal comma
    /// is common in many countries. The typographic minus "−", as in the hints, works like "-".
    /// </summary>
    /// <remarks>
    /// Inputs like "1e400" are too large for a double and would become infinity.
    /// They are rejected here, so no calculator has to check for infinity itself.
    /// </remarks>
    public static bool TryParse(string? text, out double value)
    {
        value = double.NaN;

        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        string normalizedText = text.Trim().Replace(',', '.').Replace('−', '-');
        return double.TryParse(normalizedText, NumberStyles.Float, Invariant, out value)
            && double.IsFinite(value);
    }

    /// <summary>
    /// Parses a number that must be greater than zero, like a frequency, a distance or a rise time.
    /// </summary>
    public static bool TryParsePositive(string? text, out double value)
    {
        return TryParse(text, out value) && value > 0;
    }

    /// <summary>
    /// Formats a result. Logarithmic values are shown with two decimal places,
    /// linear values with up to six significant digits. Very large or very small
    /// linear values are shown in scientific notation, so they stay readable.
    /// </summary>
    public static string Format(double value, Scale scale)
    {
        // Some results are infinite by definition, for example the return loss of a perfect match.
        if (double.IsPositiveInfinity(value))
        {
            return "∞";
        }

        // For example two equal signals in antiphase, which cancel completely.
        if (double.IsNegativeInfinity(value))
        {
            return "−∞";
        }

        if (scale == Scale.Logarithmic)
        {
            // Prevents "-0.00" for values that are just below zero.
            if (Math.Abs(value) < 0.005)
            {
                value = 0;
            }

            return value.ToString("0.00", Invariant);
        }

        // Rounded first, so 999999.7 is shown as "1.000E+6" in scientific notation and not as "1E+06" from G6.
        value = RoundToSignificantDigits(value);

        double magnitude = Math.Abs(value);
        if (magnitude == 0)
        {
            return "0";
        }

        if (magnitude >= 1e-3 && magnitude < 1e6)
        {
            return value.ToString("G6", Invariant);
        }

        return value.ToString("0.000E+0", Invariant);
    }

    /// <summary>
    /// Formats a linear value with a metric prefix, so the number stays between 1 and 1000.
    /// For example, 0.1249 with the base unit "m" becomes "124.9" and "mm".
    /// </summary>
    public static (string Value, string Unit) FormatWithPrefix(double value, string baseUnit)
    {
        // Zero and infinity have no fitting prefix, so they are shown in the base unit ("0 Ω", "∞ Hz").
        if (value == 0)
        {
            return ("0", baseUnit);
        }

        if (double.IsPositiveInfinity(value))
        {
            return ("∞", baseUnit);
        }

        // Rounded first, so 0.9999996 V is shown as 1 V and not as 1000 mV.
        value = RoundToSignificantDigits(value);

        (double factor, string prefix) = ChoosePrefix(value);
        return (Format(value / factor, Scale.Linear), prefix + baseUnit);
    }

    /// <summary>
    /// Rounds to the six significant digits that the results show.
    /// </summary>
    private static double RoundToSignificantDigits(double value)
    {
        return double.Parse(value.ToString("G6", Invariant), Invariant);
    }

    /// <summary>
    /// A short text for a chart label, with a metric prefix and four significant digits, for example "223.6 mV".
    /// A chart is only read roughly, and the table next to it has the exact value.
    /// </summary>
    public static string FormatShort(double value, string baseUnit)
    {
        if (value == 0 || double.IsInfinity(value))
        {
            (string text, string unit) = FormatWithPrefix(value, baseUnit);
            return $"{text} {unit}";
        }

        // Rounded first, so 0.99996 V is labeled 1 V and not 1000 mV.
        value = double.Parse(value.ToString("G4", Invariant), Invariant);

        (double factor, string prefix) = ChoosePrefix(value);
        return $"{(value / factor).ToString("G4", Invariant)} {prefix}{baseUnit}";
    }

    /// <summary>
    /// The metric prefix that keeps the number between 1 and 1000. Below 1 pico, the smallest prefix is used.
    /// </summary>
    private static (double Factor, string Prefix) ChoosePrefix(double value)
    {
        (double Factor, string Prefix)[] prefixes =
        [
            (1e9, "G"), (1e6, "M"), (1e3, "k"), (1, ""), (1e-3, "m"), (1e-6, "µ"), (1e-9, "n"), (1e-12, "p"),
        ];

        foreach ((double factor, string prefix) in prefixes)
        {
            if (Math.Abs(value) >= factor)
            {
                return (factor, prefix);
            }
        }

        return (1e-12, "p");
    }

    /// <summary>
    /// Formats a value that is written back into an input field, for example a velocity factor
    /// that was calculated from the permittivity. Four significant digits are enough by default.
    /// Values that are calculated further should use more digits, so rounding does not show up in the results.
    /// </summary>
    public static string FormatInput(double value, int significantDigits = 4)
    {
        return value.ToString("G" + significantDigits, Invariant);
    }
}
