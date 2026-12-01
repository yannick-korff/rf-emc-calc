using RfCalc.Core;

namespace RfCalc.Web.Components;

/// <summary>
/// One line in a result table: an optional label, the formatted value and its unit.
/// </summary>
/// <remarks>
/// Rows are created with the factory methods <see cref="Linear"/>, <see cref="WithPrefix"/>
/// and <see cref="InDecibel"/>, so every card formats its results in the same way.
/// </remarks>
public sealed class ResultRow
{
    private ResultRow(string value, string unit, string? label, bool isHighlighted)
    {
        Value = value;
        Unit = unit;
        Label = label;
        IsHighlighted = isHighlighted;
    }

    public string Value { get; }

    public string Unit { get; }

    /// <summary>
    /// A short description in front of the value, for example "λ/4". Can be empty.
    /// </summary>
    public string? Label { get; }

    /// <summary>
    /// Marks the row that matches the input or the value that is searched for.
    /// </summary>
    public bool IsHighlighted { get; }

    /// <summary>
    /// A linear value in a fixed unit, for example 223.607 mV.
    /// </summary>
    public static ResultRow Linear(double value, string unit, string? label = null, bool isHighlighted = false)
    {
        return new ResultRow(NumberFormatting.Format(value, Scale.Linear), unit, label, isHighlighted);
    }

    /// <summary>
    /// A linear value with a metric prefix that fits its size, for example 0.1249 m as 124.9 mm.
    /// </summary>
    public static ResultRow WithPrefix(double value, string baseUnit, string? label = null, bool isHighlighted = false)
    {
        (string formattedValue, string unit) = NumberFormatting.FormatWithPrefix(value, baseUnit);
        return new ResultRow(formattedValue, unit, label, isHighlighted);
    }

    /// <summary>
    /// A logarithmic value with two decimal places, for example 106.99 dBµV.
    /// </summary>
    public static ResultRow InDecibel(double value, string unit, string? label = null, bool isHighlighted = false)
    {
        return new ResultRow(NumberFormatting.Format(value, Scale.Logarithmic), unit, label, isHighlighted);
    }
}
