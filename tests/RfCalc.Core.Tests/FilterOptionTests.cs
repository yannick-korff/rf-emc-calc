using RfCalc.Core;

namespace RfCalc.Core.Tests;

/// <summary>
/// The options of the filter calculators: the load of the RC filter and the smaller E series.
/// </summary>
public class FilterOptionTests
{
    [Fact]
    public void ALoadMovesTheCornerOfAnRcLowPassUp()
    {
        // 1 kΩ with a 10 kΩ load: R ∥ R_L = 909.1 Ω, so the corner moves up by 10 %,
        // and the divider loses 20·lg(11 / 10) = 0.83 dB in the passband.
        double effectiveOhm = RcFilter.EffectiveResistanceOhm(1000, 10000);

        Assert.Equal(909.09, effectiveOhm, 1e-2);
        Assert.Equal(1.1, RcFilter.CornerFrequencyHz(effectiveOhm, 1e-9) / RcFilter.CornerFrequencyHz(1000, 1e-9), 1e-12);
        Assert.Equal(0.8279, RcFilter.PassbandLossDb(FilterType.LowPass, 1000, 10000), 1e-4);
    }

    [Fact]
    public void AHighPassHasNoPassbandLossFromTheLoad()
    {
        Assert.Equal(0, RcFilter.PassbandLossDb(FilterType.HighPass, 1000, 10000));
    }

    [Fact]
    public void WithoutALoadOnlyRCounts()
    {
        Assert.Equal(1000, RcFilter.EffectiveResistanceOhm(1000, null));
        Assert.Equal(0, RcFilter.PassbandLossDb(FilterType.LowPass, 1000, null));
    }

    [Theory]
    [InlineData(1.1e-9, ESeries.E6, 1.0e-9)]
    [InlineData(2.6e-9, ESeries.E6, 2.2e-9)]   // √(22 · 33) = 26.9, so 26 is still closer to 22
    [InlineData(2.8e-9, ESeries.E6, 3.3e-9)]
    [InlineData(1.06e-9, ESeries.E12, 1.0e-9)]
    [InlineData(8.6e-9, ESeries.E12, 8.2e-9)]
    [InlineData(9.2e-9, ESeries.E12, 10e-9)]
    public void TheNearestValueOfTheSmallSeriesIsFound(double value, ESeries series, double expected)
    {
        Assert.Equal(expected, StandardValue.Nearest(value, series), expected * 1e-9);
    }
}
