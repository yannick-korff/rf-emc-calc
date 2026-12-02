using RfCalc.Core;

namespace RfCalc.Core.Tests;

public class FilterTests
{
    // ---------- Corner frequency and order ----------

    [Fact]
    public void OneKiloohmAnd100NanofaradHaveTheCornerAt1Point59Kilohertz()
    {
        Assert.Equal(1591.55, FilterOrder.RcCornerFrequencyHz(1e3, 100e-9), 1e-2);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(7)]
    public void EveryButterworthOrderHas3DecibelAtTheCorner(int order)
    {
        Assert.Equal(3.0103, FilterOrder.ButterworthAttenuationDb(order, 1e6, 1e6), 1e-4);
    }

    [Fact]
    public void FortyDecibelOneDecadeAboveTheCornerNeedsTheSecondOrder()
    {
        // 2nd order: 10·lg(1 + 10⁴) = 40.0004 dB, which just reaches 40 dB.
        Assert.Equal(2, FilterOrder.RequiredButterworthOrder(40, 1e6, 100e3));
        Assert.Equal(2, FilterOrder.RuleOfThumbOrder(40, 1e6, 100e3));
    }

    [Fact]
    public void SixtyDecibelHalfADecadeAboveTheCornerNeedsTheSeventhOrder()
    {
        // x = √10 = 3.162, n ≥ lg(10⁶ − 1) / (2 · 0.5) = 6.0
        Assert.Equal(6, FilterOrder.RequiredButterworthOrder(60, Math.Sqrt(10) * 1e5, 1e5));
    }

    [Fact]
    public void BelowTheCornerNoOrderIsEnough()
    {
        Assert.False(FilterOrder.CanReach(50e3, 100e3));
        Assert.Throws<ArgumentOutOfRangeException>(() => FilterOrder.RequiredButterworthOrder(40, 50e3, 100e3));
    }

    // ---------- EMI line filter ----------

    [Fact]
    public void TheCommonModeCornerUsesBothYCapacitorsInParallel()
    {
        // 10 mH with 2 · 2.2 nF: f = 1 / (2π · √(10e-3 · 4.4e-9)) = 23.99 kHz
        Assert.Equal(23993.5, EmiLineFilter.CommonModeCornerHz(10e-3, 2.2e-9), 0.1);
    }

    [Fact]
    public void TheAttenuationRisesWith40DecibelPerDecadeAboveTheCorner()
    {
        Assert.Equal(0, EmiLineFilter.ApproximateAttenuationDb(100e3, 50e3), 1e-12);
        Assert.Equal(40, EmiLineFilter.ApproximateAttenuationDb(100e3, 1e6), 1e-9);
    }

    [Fact]
    public void A2Point2NanofaradYCapacitorLeaksAbout0Point16MilliampereAt230Volt()
    {
        Assert.Equal(0.159e-3, EmiLineFilter.LeakageCurrentAmpere(230, 50, 2.2e-9), 0.001e-3);
    }

    [Fact]
    public void TheDischargeResistorBringsTheXCapacitorBelowTheSafeVoltageInTime()
    {
        // 470 nF from 325.3 V to 60 V in 1 s: R = 1 / (470e-9 · ln(325.3 / 60)) = 1.2587 MΩ
        double resistance = EmiLineFilter.MaximumDischargeResistanceOhm(470e-9, 230, 60, 1);

        Assert.Equal(1.2587e6, resistance, 1e2);
        Assert.Equal(0.042, EmiLineFilter.DischargeResistorPowerWatt(230, resistance), 1e-3);
    }

    // ---------- Ladder filter ----------

    [Fact]
    public void TheButterworthPrototypeOfThirdOrderIs1And2And1()
    {
        IReadOnlyList<double> g = LadderFilter.PrototypeValues(FilterResponse.Butterworth, 3, 0);

        Assert.Equal([1, 2, 1, 1], g.Select(value => Math.Round(value, 9)));
    }

    [Fact]
    public void TheChebyshevPrototypeWithHalfADecibelRippleMatchesTheTable()
    {
        // Pozar, table 8.4: N = 3, 0.5 dB ripple
        IReadOnlyList<double> g = LadderFilter.PrototypeValues(FilterResponse.Chebyshev, 3, 0.5);

        Assert.Equal(1.5963, g[0], 1e-4);
        Assert.Equal(1.0967, g[1], 1e-4);
        Assert.Equal(1.5963, g[2], 1e-4);
        Assert.Equal(1, g[3], 1e-9);
    }

    [Fact]
    public void AThirdOrderButterworthLowPassAt100MegahertzHasTheKnownValues()
    {
        LadderFilterDesign design = LadderFilter.Design(FilterResponse.Butterworth, FilterType.LowPass, 3, 100e6, 50, 0);

        // C = 1 / (50 Ω · 2π · 100 MHz) = 31.83 pF, L = 2 · 50 Ω / (2π · 100 MHz) = 159.2 nH
        Assert.Equal(ElementKind.Capacitor, design.Elements[0].Kind);
        Assert.Equal(31.83e-12, design.Elements[0].Value, 0.01e-12);
        Assert.Equal(ElementKind.Inductor, design.Elements[1].Kind);
        Assert.Equal(159.15e-9, design.Elements[1].Value, 0.01e-9);
        Assert.Equal(50, design.LoadResistanceOhm, 1e-9);
    }

    [Theory]
    [InlineData(FilterResponse.Butterworth, FilterType.LowPass, 3)]
    [InlineData(FilterResponse.Butterworth, FilterType.LowPass, 6)]
    [InlineData(FilterResponse.Butterworth, FilterType.HighPass, 5)]
    [InlineData(FilterResponse.Chebyshev, FilterType.LowPass, 5)]
    [InlineData(FilterResponse.Chebyshev, FilterType.LowPass, 4)]
    [InlineData(FilterResponse.Chebyshev, FilterType.HighPass, 4)]
    public void TheSimulatedLadderHasTheIdealResponse(FilterResponse response, FilterType type, int order)
    {
        const double CornerHz = 10e6;
        LadderFilterDesign design = LadderFilter.Design(response, type, order, CornerHz, 50, 0.5);

        foreach (double frequencyHz in new[] { 1e6, 5e6, 9e6, 10e6, 12e6, 20e6, 100e6 })
        {
            double ideal = LadderFilter.IdealAttenuationDb(response, type, order, 0.5, frequencyHz, CornerHz);
            double simulated = LadderFilter.AttenuationDb(design, frequencyHz);

            Assert.Equal(ideal, simulated, 1e-6);
        }
    }

    [Fact]
    public void AnEvenChebyshevNeedsADifferentLoad()
    {
        LadderFilterDesign design = LadderFilter.Design(FilterResponse.Chebyshev, FilterType.LowPass, 4, 10e6, 50, 0.5);

        Assert.NotEqual(50, design.LoadResistanceOhm, 1e-3);
    }

    // ---------- Decoupling ----------

    [Fact]
    public void HundredNanofaradWithOneNanohenryResonatesAt15Point9Megahertz()
    {
        var capacitor = new DecouplingCapacitor(100e-9, 1e-9, 0.02);

        Assert.Equal(15.9155e6, capacitor.SelfResonanceHz, 1e2);
        Assert.Equal(0.02, capacitor.Impedance(capacitor.SelfResonanceHz).Magnitude, 1e-9);
    }

    [Fact]
    public void TwoDifferentCapacitorsHaveAnAntiResonanceBetweenTheirSelfResonances()
    {
        var large = new DecouplingCapacitor(100e-9, 1e-9, 0.02);
        var small = new DecouplingCapacitor(1e-9, 1e-9, 0.1);

        IReadOnlyList<DecouplingNetwork.Peak> peaks = DecouplingNetwork.AntiResonances([large, small], 1e6, 1e9);

        Assert.Single(peaks);
        Assert.InRange(peaks[0].FrequencyHz, large.SelfResonanceHz, small.SelfResonanceHz);

        // The peak is far above both minima, which are about the ESR.
        Assert.True(peaks[0].ImpedanceOhm > 1);
    }
}
