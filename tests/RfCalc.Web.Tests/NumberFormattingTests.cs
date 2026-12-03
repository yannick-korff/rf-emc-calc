using RfCalc.Core;

namespace RfCalc.Web.Tests;

/// <summary>
/// Parsing and formatting of numbers, which every card uses.
/// </summary>
public class NumberFormattingTests
{
    [Theory]
    [InlineData("1.5", 1.5)]
    [InlineData("1,5", 1.5)]
    [InlineData("−3", -3)]       // the typographic minus from the hints
    [InlineData("1e−3", 1e-3)]
    [InlineData(" 42 ", 42)]
    public void NumbersAreParsedInTheUsualForms(string text, double expected)
    {
        Assert.True(NumberFormatting.TryParse(text, out double value));
        Assert.Equal(expected, value, 1e-12);
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("1e400")]
    [InlineData("NaN")]
    public void InvalidOrInfiniteNumbersAreRejected(string text)
    {
        Assert.False(NumberFormatting.TryParse(text, out _));
    }

    [Theory]
    [InlineData(999999.7, "1.000E+6")]
    [InlineData(999999.4, "999999")]
    [InlineData(0.000999, "9.990E-4")]
    [InlineData(123.456789, "123.457")]
    public void LinearValuesAreRoundedBeforeTheFormIsChosen(double value, string expected)
    {
        Assert.Equal(expected, NumberFormatting.Format(value, Scale.Linear));
    }

    [Theory]
    [InlineData(0.9999996, "1", "V")]
    [InlineData(0.9999994, "999.999", "mV")]
    [InlineData(1500, "1.5", "kV")]
    public void ThePrefixFollowsTheRoundedValue(double value, string expectedValue, string expectedUnit)
    {
        Assert.Equal((expectedValue, expectedUnit), NumberFormatting.FormatWithPrefix(value, "V"));
    }

    [Fact]
    public void AShortChartLabelIsRoundedBeforeThePrefixToo()
    {
        Assert.Equal("1 V", NumberFormatting.FormatShort(0.99996, "V"));
        Assert.Equal("223.6 mV", NumberFormatting.FormatShort(0.2236068, "V"));
    }

    [Theory]
    [InlineData(double.PositiveInfinity, "∞")]
    [InlineData(double.NegativeInfinity, "−∞")]
    [InlineData(-0.001, "0.00")]
    [InlineData(3.0103, "3.01")]
    public void DecibelValuesHaveTwoDecimals(double value, string expected)
    {
        Assert.Equal(expected, NumberFormatting.Format(value, Scale.Logarithmic));
    }
}
