using RfCalc.Core;

namespace RfCalc.Core.Tests;

/// <summary>
/// The expected values are textbook values, which are commonly used in RF and EMC labs.
/// </summary>
public class LevelConverterTests
{
    private const double FiftyOhm = 50;
    private const double SeventyFiveOhm = 75;

    [Fact]
    public void ZeroDecibelMilliwattAt50OhmIs106Point99DecibelMicrovolt()
    {
        double result = LevelConverter.Convert(0, LevelUnit.DecibelMilliwatt, LevelUnit.DecibelMicrovolt, FiftyOhm);

        Assert.Equal(106.99, result, 0.01);
    }

    [Fact]
    public void ZeroDecibelMilliwattAt75OhmIs108Point75DecibelMicrovolt()
    {
        double result = LevelConverter.Convert(0, LevelUnit.DecibelMilliwatt, LevelUnit.DecibelMicrovolt, SeventyFiveOhm);

        Assert.Equal(108.75, result, 0.01);
    }

    [Fact]
    public void OneVoltIs120DecibelMicrovolt()
    {
        double result = LevelConverter.Convert(1, LevelUnit.Volt, LevelUnit.DecibelMicrovolt, FiftyOhm);

        Assert.Equal(120, result, 1e-9);
    }

    [Fact]
    public void OneMilliwattAt50OhmIs223Point6Millivolt()
    {
        double result = LevelConverter.Convert(1, LevelUnit.Milliwatt, LevelUnit.Millivolt, FiftyOhm);

        Assert.Equal(223.607, result, 0.001);
    }

    [Fact]
    public void ThirtyDecibelMilliwattIsOneWatt()
    {
        double result = LevelConverter.Convert(30, LevelUnit.DecibelMilliwatt, LevelUnit.Watt, FiftyOhm);

        Assert.Equal(1, result, 1e-12);
    }

    [Fact]
    public void OneVoltAt50OhmDrives20Milliampere()
    {
        double result = LevelConverter.Convert(1, LevelUnit.Volt, LevelUnit.Milliampere, FiftyOhm);

        Assert.Equal(20, result, 1e-12);
    }

    [Fact]
    public void At50OhmTheCurrentLevelIs33Point98DecibelBelowTheVoltageLevel()
    {
        double result = LevelConverter.Convert(60, LevelUnit.DecibelMicrovolt, LevelUnit.DecibelMicroampere, FiftyOhm);

        Assert.Equal(26.02, result, 0.01);
    }

    [Fact]
    public void OneMilliwattAt50OhmIs4Point47Milliampere()
    {
        double result = LevelConverter.Convert(1, LevelUnit.Milliwatt, LevelUnit.Milliampere, FiftyOhm);

        Assert.Equal(4.4721, result, 0.0001);
    }

    [Fact]
    public void NegativeDecibelValuesAreValid()
    {
        double result = LevelConverter.Convert(-20, LevelUnit.DecibelMicrovolt, LevelUnit.Microvolt, FiftyOhm);

        Assert.Equal(0.1, result, 1e-12);
    }

    public static TheoryData<string> AllUnitSymbols()
    {
        var symbols = new TheoryData<string>();
        foreach (LevelUnit unit in LevelUnit.All)
        {
            symbols.Add(unit.Symbol);
        }

        return symbols;
    }

    [Theory]
    [MemberData(nameof(AllUnitSymbols))]
    public void EveryUnitConvertsBackToTheSameVoltage(string symbol)
    {
        LevelUnit unit = LevelUnit.FromSymbol(symbol);
        const double volts = 0.0123;

        double valueInUnit = LevelConverter.FromVolts(volts, unit, SeventyFiveOhm);
        double voltsAgain = LevelConverter.ToVolts(valueInUnit, unit, SeventyFiveOhm);

        Assert.Equal(volts, voltsAgain, 1e-12);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(double.NaN)]
    public void LinearValuesThatAreNotPositiveAreRejected(double value)
    {
        Assert.False(LevelConverter.IsValidValue(value, LevelUnit.Volt));
        Assert.Throws<ArgumentOutOfRangeException>(() => LevelConverter.ToVolts(value, LevelUnit.Volt, FiftyOhm));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-50)]
    [InlineData(double.PositiveInfinity)]
    public void ImpedancesThatAreNotPositiveAndFiniteAreRejected(double impedanceOhm)
    {
        Assert.False(LevelConverter.IsValidImpedance(impedanceOhm));
        Assert.Throws<ArgumentOutOfRangeException>(() => LevelConverter.ToVolts(1, LevelUnit.Volt, impedanceOhm));
    }

    [Fact]
    public void EverySymbolIsUnique()
    {
        var symbols = new HashSet<string>();
        foreach (LevelUnit unit in LevelUnit.All)
        {
            Assert.True(symbols.Add(unit.Symbol), $"The symbol {unit.Symbol} is used twice.");
        }
    }

    [Fact]
    public void UnknownSymbolsAreRejected()
    {
        Assert.Throws<ArgumentException>(() => LevelUnit.FromSymbol("dBfoo"));
    }
}
