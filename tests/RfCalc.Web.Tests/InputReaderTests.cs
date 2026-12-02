using RfCalc.Web;

namespace RfCalc.Web.Tests;

public class InputReaderTests
{
    [Fact]
    public void AValidNumberGivesNoMessage()
    {
        Assert.True(InputReader.TryReadPositive("2.5", "distance", out double distance, out string? message));
        Assert.Equal(2.5, distance);
        Assert.Null(message);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("abc")]
    [InlineData("")]
    public void ANumberThatIsNotPositiveGivesTheMessageWithTheName(string text)
    {
        Assert.False(InputReader.TryReadPositive(text, "distance", out _, out string? message));
        Assert.Equal("The distance must be a number greater than zero.", message);
    }

    [Fact]
    public void AHintFollowsTheMessage()
    {
        Assert.False(InputReader.TryReadNumber("x", "cable loss", out _, out string? message, hint: "Use 0 if there is no cable."));
        Assert.Equal("The cable loss must be a number. Use 0 if there is no cable.", message);
    }

    [Fact]
    public void ANegativeNumberIsANumber()
    {
        Assert.True(InputReader.TryReadNumber("-3", "level", out double level, out _));
        Assert.Equal(-3, level);
    }

    [Fact]
    public void AValueWithAUnitIsConvertedIntoTheSiUnit()
    {
        Assert.True(InputReader.TryReadPositive("100", "MHz", UnitOption.Frequency, "frequency", out double frequencyHz, out _));
        Assert.Equal(100e6, frequencyHz);
    }

    [Fact]
    public void AValueThatOverflowsInTheSiUnitIsOutsideTheRange()
    {
        // 1e308 GHz is a valid number, but 1e317 Hz is infinite for a double.
        Assert.False(InputReader.TryReadPositive("1e308", "GHz", UnitOption.Frequency, "frequency", out _, out string? message));
        Assert.Equal("The inputs are outside the range that can be calculated.", message);
    }
}
