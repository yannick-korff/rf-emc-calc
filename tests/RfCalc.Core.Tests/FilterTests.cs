using RfCalc.Core;

namespace RfCalc.Core.Tests;

public class FilterTests
{
    private static LadderFilterSpec Spec(
        FilterType type,
        int order,
        FilterResponse response = FilterResponse.Butterworth,
        double frequencyHz = 10e6,
        double bandwidthHz = 2e6) =>
        new(response, type, order, frequencyHz, bandwidthHz, ImpedanceOhm: 50, RippleDb: 0.5);

    // ---------- RC filter ----------

    [Fact]
    public void OneKiloohmAnd100NanofaradHaveTheCornerAt1Point59Kilohertz()
    {
        Assert.Equal(1591.55, RcFilter.CornerFrequencyHz(1e3, 100e-9), 1e-2);
        Assert.Equal(100e-9, RcFilter.CapacitanceFaradForCorner(1591.549, 1e3), 1e-12);
    }

    [Fact]
    public void AnRcLowPassHas3DecibelAtTheCornerAnd20DecibelPerDecadeAbove()
    {
        Assert.Equal(3.0103, RcFilter.AttenuationDb(FilterType.LowPass, 1e3, 1e3), 1e-4);
        Assert.Equal(40.0004, RcFilter.AttenuationDb(FilterType.LowPass, 100e3, 1e3), 1e-4);
    }

    [Fact]
    public void AnRcHighPassIsTheMirrorImage()
    {
        Assert.Equal(
            RcFilter.AttenuationDb(FilterType.LowPass, 100e3, 1e3),
            RcFilter.AttenuationDb(FilterType.HighPass, 10, 1e3),
            1e-9);
    }

    [Fact]
    public void AnRcFilterCannotBeABandPass()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => RcFilter.AttenuationDb(FilterType.BandPass, 1e3, 1e3));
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

    // ---------- LC filter: prototype and scaling ----------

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
        LadderFilterDesign design = LadderFilter.Design(Spec(FilterType.LowPass, 3, frequencyHz: 100e6));

        // C = 1 / (50 Ω · 2π · 100 MHz) = 31.83 pF, L = 2 · 50 Ω / (2π · 100 MHz) = 159.2 nH
        Assert.Equal(BranchKind.Capacitor, design.Branches[0].Kind);
        Assert.Equal(31.83e-12, design.Branches[0].CapacitanceFarad, 0.01e-12);
        Assert.Equal(BranchKind.Inductor, design.Branches[1].Kind);
        Assert.Equal(159.15e-9, design.Branches[1].InductanceHenry, 0.01e-9);
        Assert.Equal(50, design.LoadResistanceOhm, 1e-9);
    }

    [Theory]
    [InlineData(FilterType.BandPass)]
    [InlineData(FilterType.BandStop)]
    public void AllResonatorsOfABandFilterAreTunedToTheCenter(FilterType type)
    {
        LadderFilterDesign design = LadderFilter.Design(Spec(type, 5));

        foreach (LadderBranch branch in design.Branches)
        {
            double resonanceHz = Reactance.ResonanceFrequencyHz(branch.InductanceHenry, branch.CapacitanceFarad);
            Assert.Equal(10e6, resonanceHz, 1e-3);
        }
    }

    [Fact]
    public void AnEvenChebyshevNeedsTheLoadFromPozarTable8Point4()
    {
        // Pozar, table 8.4, 0.5 dB ripple, N = 4: g = 1.6703, 1.1926, 2.3661, 0.8419 and g₅ = 1.9841.
        // Starting with a shunt element, the last one is in series, so g₅ is a conductance: 50 Ω / 1.9841.
        LadderFilterDesign design = LadderFilter.Design(Spec(FilterType.LowPass, 4, FilterResponse.Chebyshev));
        IReadOnlyList<double> g = LadderFilter.PrototypeValues(FilterResponse.Chebyshev, 4, 0.5);

        Assert.Equal(50 / 1.9841, design.LoadResistanceOhm, 1e-2);
        Assert.Equal(1.6703, g[0], 1e-4);
        Assert.Equal(1.1926, g[1], 1e-4);
        Assert.Equal(2.3661, g[2], 1e-4);
        Assert.Equal(0.8419, g[3], 1e-4);
    }

    [Fact]
    public void AnEvenChebyshevStartingInSeriesNeedsAHigherLoad()
    {
        // Starting with a series element, the last one is a shunt, so g₅ is a resistance: 50 Ω · 1.9841.
        LadderFilterSpec spec = Spec(FilterType.LowPass, 4, FilterResponse.Chebyshev) with { FirstElement = ElementPosition.Series };
        LadderFilterDesign design = LadderFilter.Design(spec);

        Assert.Equal(50 * 1.9841, design.LoadResistanceOhm, 1e-2);
        Assert.Equal(ElementPosition.Series, design.Branches[0].Position);
        Assert.Equal(BranchKind.Inductor, design.Branches[0].Kind);
    }

    // ---------- LC filter: the simulated ladder against the ideal response ----------

    [Theory]
    [InlineData(FilterResponse.Butterworth, FilterType.LowPass, 3)]
    [InlineData(FilterResponse.Butterworth, FilterType.LowPass, 6)]
    [InlineData(FilterResponse.Butterworth, FilterType.HighPass, 5)]
    [InlineData(FilterResponse.Butterworth, FilterType.BandPass, 3)]
    [InlineData(FilterResponse.Butterworth, FilterType.BandStop, 4)]
    [InlineData(FilterResponse.Chebyshev, FilterType.LowPass, 5)]
    [InlineData(FilterResponse.Chebyshev, FilterType.LowPass, 4)]
    [InlineData(FilterResponse.Chebyshev, FilterType.HighPass, 4)]
    [InlineData(FilterResponse.Chebyshev, FilterType.BandPass, 4)]
    [InlineData(FilterResponse.Chebyshev, FilterType.BandStop, 3)]
    public void TheSimulatedLadderHasTheIdealResponse(FilterResponse response, FilterType type, int order)
    {
        // Both ladders, the one starting with a shunt and its dual starting in series, have the same response.
        foreach (ElementPosition firstElement in new[] { ElementPosition.Shunt, ElementPosition.Series })
        {
            AssertIdealResponse(Spec(type, order, response) with { FirstElement = firstElement });
        }
    }

    private static void AssertIdealResponse(LadderFilterSpec spec)
    {
        LadderFilterDesign design = LadderFilter.Design(spec);

        foreach (double frequencyHz in new[] { 1e6, 5e6, 8e6, 9e6, 10e6, 11e6, 12e6, 20e6, 100e6 })
        {
            double ideal = LadderFilter.IdealAttenuationDb(spec, frequencyHz);
            double simulated = LadderFilter.AttenuationDb(design, frequencyHz);

            // At the center of a band-stop, the ideal filter blocks completely. The simulation can give
            // a huge finite number there, because rounding leaves a tiny rest.
            if (double.IsPositiveInfinity(ideal))
            {
                Assert.True(simulated > 300, $"Only {simulated} dB at the center of the band-stop.");
                continue;
            }

            Assert.Equal(ideal, simulated, 1e-6);
        }
    }

    [Fact]
    public void ABandPassLetsTheCenterThroughAndABandStopBlocksIt()
    {
        LadderFilterDesign bandPass = LadderFilter.Design(Spec(FilterType.BandPass, 3));
        LadderFilterDesign bandStop = LadderFilter.Design(Spec(FilterType.BandStop, 3));

        Assert.Equal(0, LadderFilter.AttenuationDb(bandPass, 10e6), 1e-9);
        Assert.True(LadderFilter.AttenuationDb(bandStop, 10e6) > 100);
    }

    // ---------- LC filter: required order ----------

    [Fact]
    public void FortyDecibelOneDecadeAboveTheCornerNeedsTheSecondOrder()
    {
        double normalized = LadderFilter.NormalizedFrequency(FilterType.LowPass, 1e6, 100e3, 0);

        // 2nd order: 10·lg(1 + 10⁴) = 40.0004 dB, which just reaches 40 dB.
        Assert.Equal(2, LadderFilter.RequiredOrder(FilterResponse.Butterworth, 0, normalized, 40));
    }

    [Fact]
    public void SixtyDecibelHalfADecadeAboveTheCornerNeedsTheSixthOrder()
    {
        // Ω = √10, n ≥ lg(10⁶ − 1) / (2 · 0.5) = 6.0
        Assert.Equal(6, LadderFilter.RequiredOrder(FilterResponse.Butterworth, 0, Math.Sqrt(10), 60));
    }

    [Fact]
    public void ChebyshevNeedsALowerOrderThanButterworth()
    {
        int? butterworth = LadderFilter.RequiredOrder(FilterResponse.Butterworth, 0.5, 2, 50);
        int? chebyshev = LadderFilter.RequiredOrder(FilterResponse.Chebyshev, 0.5, 2, 50);

        Assert.Equal(9, butterworth);
        Assert.Equal(6, chebyshev);
    }

    [Fact]
    public void TheRequiredOrderReallyReachesTheAttenuation()
    {
        LadderFilterSpec spec = Spec(FilterType.BandPass, 1);
        double normalized = LadderFilter.NormalizedFrequency(FilterType.BandPass, 14e6, 10e6, 2e6);
        int order = LadderFilter.RequiredOrder(FilterResponse.Butterworth, 0, normalized, 40)!.Value;

        Assert.True(LadderFilter.IdealAttenuationDb(spec with { Order = order }, 14e6) >= 40);
        Assert.True(LadderFilter.IdealAttenuationDb(spec with { Order = order - 1 }, 14e6) < 40);
    }

    [Fact]
    public void AtTheCenterOfABandStopTheFirstOrderIsEnough()
    {
        double normalized = LadderFilter.NormalizedFrequency(FilterType.BandStop, 10e6, 10e6, 2e6);

        Assert.True(double.IsPositiveInfinity(normalized));
        Assert.Equal(1, LadderFilter.RequiredOrder(FilterResponse.Butterworth, 0, normalized, 60));
    }

    [Fact]
    public void InThePassbandOrBeyondTheMaximumNoOrderIsFound()
    {
        Assert.Null(LadderFilter.RequiredOrder(FilterResponse.Butterworth, 0, 0.5, 40));
        Assert.Null(LadderFilter.RequiredOrder(FilterResponse.Butterworth, 0, 1.01, 100));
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

    [Fact]
    public void AnAntiResonanceWithSmallEsrIsFoundAtItsFullHeight()
    {
        // With a small ESR, the peak is narrower than the sampling step. Sampling alone gives about 30 Ω here.
        var large = new DecouplingCapacitor(100e-9, 0.5e-9, 0.002);
        var small = new DecouplingCapacitor(1e-9, 0.4e-9, 0.002);

        // For two branches with little loss, the reactances cancel at ω² = (1/C₁ + 1/C₂) / (L₁ + L₂),
        // and the peak is |Z| ≈ X₁² / (R₁ + R₂), with the reactance X₁ of one branch there.
        double omega = Math.Sqrt((1 / 100e-9 + 1 / 1e-9) / (0.5e-9 + 0.4e-9));
        double reactance = omega * 0.5e-9 - 1 / (omega * 100e-9);
        double expectedPeakOhm = reactance * reactance / (0.002 + 0.002);
        double expectedFrequencyHz = omega / (2 * Math.PI);

        IReadOnlyList<DecouplingNetwork.Peak> peaks = DecouplingNetwork.AntiResonances([large, small], 1e6, 1e9);

        Assert.Single(peaks);
        Assert.Equal(expectedFrequencyHz, peaks[0].FrequencyHz, expectedFrequencyHz * 1e-4);
        Assert.Equal(expectedPeakOhm, peaks[0].ImpedanceOhm, expectedPeakOhm * 1e-3);
    }

    [Fact]
    public void TheBandEdgesLieSymmetricToTheCenterOnALogScale()
    {
        // 100 MHz center and 20 MHz bandwidth: f₁ = √(10² + 100²) − 10 = 90.4988 MHz.
        (double lowerHz, double upperHz) = LadderFilter.BandEdgesHz(100e6, 20e6);

        Assert.Equal(90.4988e6, lowerHz, 1e2);
        Assert.Equal(20e6, upperHz - lowerHz, 1e-3);
        Assert.Equal(100e6 * 100e6, lowerHz * upperHz, 1e10);
    }
}
