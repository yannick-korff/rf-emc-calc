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
        double effectiveOhm = FirstOrderCorner.LoadedResistanceOhm(1000, 10000);

        Assert.Equal(909.09, effectiveOhm, 1e-2);
        Assert.Equal(1.1, FirstOrderCorner.FromRcHz(effectiveOhm, 1e-9) / FirstOrderCorner.FromRcHz(1000, 1e-9), 1e-12);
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
        Assert.Equal(1000, FirstOrderCorner.LoadedResistanceOhm(1000, null));
        Assert.Equal(0, RcFilter.PassbandLossDb(FilterType.LowPass, 1000, null));
    }

    [Fact]
    public void TheDifferentialModeCornerUsesTheLeakageAndTheXCapacitor()
    {
        // 100 µH leakage and 470 nF: f = 1 / (2π·√(100 µH · 470 nF)) = 23.215 kHz.
        Assert.Equal(23215, EmiLineFilter.DifferentialModeCornerHz(100e-6, 470e-9), 1.0);
    }

    [Fact]
    public void AChebyshevNeedsOnlyTheFirstOrderBelowItsRipple()
    {
        // 0.3 dB needed with 0.5 dB ripple: any order already gives that much at Ω = 2.
        Assert.Equal(1, LadderFilter.RequiredOrder(FilterResponse.Chebyshev, 0.5, 2, 0.3));
    }

    [Theory]
    [InlineData(8.3e-9, ESeries.E6, 10e-9)]    // √(68 · 100) = 82.5, so 83 is closer to 100 of the next decade
    [InlineData(9.2e-9, ESeries.E12, 10e-9)]
    [InlineData(1.1e-9, ESeries.E6, 1.0e-9)]
    [InlineData(2.6e-9, ESeries.E6, 2.2e-9)]   // √(22 · 33) = 26.9, so 26 is still closer to 22
    [InlineData(2.8e-9, ESeries.E6, 3.3e-9)]
    [InlineData(1.06e-9, ESeries.E12, 1.0e-9)]
    [InlineData(8.6e-9, ESeries.E12, 8.2e-9)]
    public void TheNearestValueOfTheSmallSeriesIsFound(double value, ESeries series, double expected)
    {
        Assert.Equal(expected, StandardValue.Nearest(value, series), expected * 1e-9);
    }
}
