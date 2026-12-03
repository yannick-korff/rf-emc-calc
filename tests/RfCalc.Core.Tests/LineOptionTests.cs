using RfCalc.Core;

namespace RfCalc.Core.Tests;

/// <summary>
/// The options of the line calculators: rise time definitions, decoupling counts and targets,
/// the TE₁₁ cutoff and the reverse direction of the resonance.
/// </summary>
public class LineOptionTests
{
    [Fact]
    public void AnRcStepGivesBothRiseTimesAndTheBandwidth()
    {
        // R = 1 kΩ and C = 1 nF: the step 1 − e^(−t/RC) needs RC·ln 9 from 10 to 90 % and RC·ln 4 from 20 to 80 %.
        const double TimeConstant = 1e-6;
        double tenToNinety = TimeConstant * Math.Log(9);
        double twentyToEighty = TimeConstant * Math.Log(4);

        Assert.Equal(tenToNinety, RiseTime.TenToNinetySecond(twentyToEighty, RiseTimeDefinition.TwentyToEighty), 1e-15);
        Assert.Equal(twentyToEighty, RiseTime.TwentyToEightySecond(tenToNinety), 1e-15);

        // The 3 dB bandwidth of the RC low-pass is 1 / (2π·RC) = 159.15 kHz.
        Assert.Equal(1 / (2 * Math.PI * TimeConstant), RiseTime.BandwidthHzFromRiseTime(tenToNinety), 1e-6);
    }

    [Fact]
    public void AFlatResponseNeedsMoreBandwidthForTheSameEdge()
    {
        Assert.Equal(450e6, RiseTime.BandwidthHzFromRiseTime(1e-9, StepResponse.Flat), 1e-3);
        Assert.Equal(1e-9, RiseTime.RiseTimeSecondFromBandwidth(450e6, StepResponse.Flat), 1e-18);
    }

    [Fact]
    public void EqualCapacitorsInParallelKeepTheirSelfResonance()
    {
        var single = new DecouplingCapacitor(100e-9, 1e-9, 0.02);
        DecouplingCapacitor four = single.InParallel(4);

        Assert.Equal(single.SelfResonanceHz, four.SelfResonanceHz, 1e-3);
        Assert.Equal(single.Impedance(50e6).Magnitude / 4, four.Impedance(50e6).Magnitude, 1e-12);
        Assert.Equal(DecouplingNetwork.Impedance([single, single, single, single], 50e6).Magnitude, four.Impedance(50e6).Magnitude, 1e-12);
    }

    [Fact]
    public void ACapacitorWithoutEsrIsRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new DecouplingCapacitor(100e-9, 1e-9, 0));
    }

    [Fact]
    public void TheTargetRangeEndsWhereTheReactanceReachesTheTarget()
    {
        // 100 nF, 1 nH and 20 mΩ against 100 mΩ: |X| must stay below √(0.1² − 0.02²) = 98 mΩ.
        // ω·L − 1/(ω·C) = ±98 mΩ is a quadratic equation, with the solutions 9.926 MHz and 25.52 MHz.
        var capacitor = new DecouplingCapacitor(100e-9, 1e-9, 0.02);

        DecouplingNetwork.Range range = Assert.Single(DecouplingNetwork.RangesBelow([capacitor], 0.1, 1e5, 1e9));

        Assert.Equal(9.92578e6, range.LowerHz, 10.0);
        Assert.Equal(25.5197e6, range.UpperHz, 100.0);
    }

    [Fact]
    public void ANarrowAntiResonanceAboveTheTargetSplitsTheRange()
    {
        // The peak of 67.7 Ω at 168.6 MHz is narrower than the samples, which only reach about 30 Ω.
        // A target of 50 Ω must still give two ranges, one on each side of the peak.
        var large = new DecouplingCapacitor(100e-9, 0.5e-9, 0.002);
        var small = new DecouplingCapacitor(1e-9, 0.4e-9, 0.002);

        IReadOnlyList<DecouplingNetwork.Range> ranges = DecouplingNetwork.RangesBelow([large, small], 50, 1e5, 1e10);

        Assert.Equal(2, ranges.Count);
        Assert.True(ranges[0].UpperHz < 168.6e6 && ranges[1].LowerHz > 168.6e6);
    }

    [Fact]
    public void ARangeThatReachesTheEndOfTheSearchIsMarked()
    {
        // One capacitor of 100 nF with 20 mΩ is below 1 Ω from 1.6 MHz to 159 MHz, and the search starts at 2 MHz.
        var capacitor = new DecouplingCapacitor(100e-9, 1e-9, 0.02);

        DecouplingNetwork.Range range = Assert.Single(DecouplingNetwork.RangesBelow([capacitor], 1, 2e6, 1e9));

        Assert.True(range.IsLowerAtLimit);
        Assert.False(range.IsUpperAtLimit);
        Assert.Equal(2e6, range.LowerHz, 1e-3);
    }

    [Fact]
    public void ATargetBelowTheEsrIsNeverReached()
    {
        var capacitor = new DecouplingCapacitor(100e-9, 1e-9, 0.02);

        Assert.Empty(DecouplingNetwork.RangesBelow([capacitor], 0.01, 1e5, 1e9));
    }

    [Fact]
    public void TheApc7AirLineIs50OhmAndFreeOfHigherModesUpTo18Gigahertz()
    {
        // APC-7 (IEEE 287): 3.04 mm and 7.00 mm in air. It is specified up to 18 GHz, just below the TE₁₁ cutoff.
        Assert.Equal(50, CoaxialLine.CharacteristicImpedanceOhm(3.04, 7.00, 1), 0.1);

        double cutoffHz = CoaxialLine.HigherModeCutoffHz(3.04e-3, 7.00e-3, 1);

        Assert.Equal(19.01e9, cutoffHz, 0.01e9);
    }

    [Fact]
    public void ASolidPeCableOf1And3Point5MillimeterHasItsCutoffAt28Gigahertz()
    {
        Assert.Equal(28.27e9, CoaxialLine.HigherModeCutoffHz(1e-3, 3.5e-3, 2.25), 0.01e9);
    }

    [Fact]
    public void TheReverseResonanceGivesThePartBack()
    {
        double resonanceHz = Reactance.ResonanceFrequencyHz(1e-9, 100e-9);

        Assert.Equal(100e-9, Reactance.CapacitanceForResonanceFarad(resonanceHz, 1e-9), 1e-18);
        Assert.Equal(1e-9, Reactance.InductanceForResonanceHenry(resonanceHz, 100e-9), 1e-20);
    }

    [Fact]
    public void ThePtfePresetMatchesPtfeWithPermittivity2Point1()
    {
        Assert.Equal(VelocityFactor.FromRelativePermittivity(2.1), CablePreset.Ptfe.VelocityFactor, 0.001);
    }
}
