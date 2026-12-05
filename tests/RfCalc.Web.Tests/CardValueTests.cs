using System.Globalization;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using RfCalc.Web.Cards;

namespace RfCalc.Web.Tests;

/// <summary>
/// Checks the values that the cards show, from the input to the result row.
/// The Core tests check the formulas, these tests check that the cards use them in the right way.
/// </summary>
public class CardValueTests : BunitContext
{
    public CardValueTests()
    {
        // The cards only call the clipboard, which needs no answer in a test.
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<CardNavigator>();
    }

    [Fact]
    public void TheEmiFilterDischargesBothXCapacitors()
    {
        // 2 × 470 nF from the peak of 230 V down to 60 V within 1 s: R = 1 s / (940 nF · ln(325.3 V / 60 V)).
        IRenderedComponent<EmiFilterCard> card = Render<EmiFilterCard>();

        Assert.Equal("629.37 kΩ", RowValue(card, "Discharge R max"));
    }

    [Fact]
    public void TheLMatchingCardShowsAllFourSolutionsForItsDefaultLoad()
    {
        // 12 − j30 Ω on 50 Ω: the shunt element can sit across the load and across the source.
        IRenderedComponent<LMatchingCard> card = Render<LMatchingCard>();

        Assert.Equal(["Solution 1", "Solution 2", "Solution 3", "Solution 4"], card.FindAll(".result-group h3").Select(heading => heading.TextContent));
        Assert.Equal(4, card.FindAll("polyline.smith-path").Count);
        Assert.Equal(2, card.FindAll("polyline.smith-path.text-color").Count);
    }

    [Fact]
    public async Task TheTrapezoidCardUsesThePauseOfALongPulse()
    {
        // 90 % duty cycle at 10 MHz: the pause of 10 ns sets f₁ = 1 / (π · 10 ns) = 31.831 MHz.
        IRenderedComponent<TrapezoidCard> card = Render<TrapezoidCard>();
        await LoadInputsAsync(card, new ShareValues { ["frequency"] = "10", ["frequencyUnit"] = "MHz", ["dutyCycle"] = "90" });

        Assert.Equal("31.831 MHz", RowValue(card, "f₁ (pause)"));
        Assert.Equal("10 ns", RowValue(card, "τ (pause)"));
    }

    [Fact]
    public async Task TheBandStopChartShowsTheWholeNotch()
    {
        // Both ends of the chart are in the passband, so the axis must reach below the notch.
        IRenderedComponent<LcFilterCard> card = Render<LcFilterCard>();
        await LoadInputsAsync(card, new ShareValues { ["type"] = "BandStop" });

        double lowestAxisValue = card.FindAll("text.axis-label[text-anchor='end']")
            .Select(label => label.TextContent.Replace('−', '-'))
            .Where(text => double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out _))
            .Min(text => double.Parse(text, CultureInfo.InvariantCulture));

        Assert.True(lowestAxisValue <= -60, $"The axis ends at {lowestAxisValue} dB.");
    }

    [Fact]
    public async Task TheLevelConverterFindsTheCarrierFromThePeakEnvelopePower()
    {
        // 0 dBm PEP with 80 % AM: the carrier is 1.8² = 3.24 times lower, so −5.11 dBm.
        IRenderedComponent<LevelConverterCard> card = Render<LevelConverterCard>();
        await LoadInputsAsync(card, new ShareValues { ["amplitudeModulation"] = "1", ["modulationDepth"] = "80", ["valueIs"] = "PeakEnvelope" });

        Assert.Equal("-5.11 dBm", RowValue(card, null, "dBm"));
        Assert.Equal("84.89 dBpW", RowValue(card, null, "dBpW"));
        Assert.Equal("0.00 dBm", RowValue(card, "PEP", "dBm"));
    }

    [Fact]
    public void TheLevelConverterShowsThePeakToPeakVoltage()
    {
        // 0 dBm at 50 Ω is 223.6 mV RMS, so 316.2 mV peak and 632.5 mV peak to peak.
        IRenderedComponent<LevelConverterCard> card = Render<LevelConverterCard>();

        Assert.Equal("632.456 mV", RowValue(card, "Peak-peak", "mV"));
        Assert.Equal("90.00 dBpW", RowValue(card, null, "dBpW"));
    }

    [Fact]
    public void TheLevelSumShowsTheAntiphaseSum()
    {
        // 40 dB and 34 dB: the amplitudes are 100 and 50.1, so the difference is 49.9, which is 33.96 dB.
        IRenderedComponent<LevelSumCard> card = Render<LevelSumCard>();

        Assert.Equal("33.96 dB", RowValue(card, "Coherent, antiphase"));
    }

    [Fact]
    public async Task TheDecibelRatioCardRejectsAnOverflowingRatio()
    {
        IRenderedComponent<DecibelRatioCard> card = Render<DecibelRatioCard>();
        await LoadInputsAsync(card, new ShareValues { ["value"] = "4000" });

        Assert.Contains("outside the range", card.Find(".message").TextContent);
        Assert.Empty(card.FindAll(".result-group"));
    }

    [Fact]
    public void TheFieldUnitsCardConvertsThreeVoltPerMeter()
    {
        IRenderedComponent<FieldUnitsCard> card = Render<FieldUnitsCard>();

        Assert.Equal("129.54 dBµV/m", RowValue(card, null, "dBµV/m"));
        Assert.Equal("7.95775 mA/m", RowValue(card, null, "mA/m"));
    }

    [Fact]
    public async Task TheRiseTimeCardConvertsATwentyToEightyRiseTime()
    {
        // 1 ns from 20 to 80 % is 1.585 ns from 10 to 90 % for one pole, so the bandwidth is 0.35 / 1.585 ns.
        IRenderedComponent<RiseTimeCard> card = Render<RiseTimeCard>();
        await LoadInputsAsync(card, new ShareValues { ["measured"] = "TwentyToEighty" });

        Assert.Equal("1.58496 ns", RowValue(card, "Rise time 10–90 %"));
        Assert.Equal("220.636 MHz", RowValue(card, "Bandwidth 0.35/tr"));
    }

    [Fact]
    public async Task TheDecouplingCardShowsTheRangeBelowTheTarget()
    {
        IRenderedComponent<DecouplingCard> card = Render<DecouplingCard>();
        await LoadInputsAsync(card, new ShareValues { ["c1"] = "", ["c3"] = "", ["target"] = "100" });

        Assert.Equal("9.92578 MHz", RowValue(card, "From"));
        Assert.Equal("25.5197 MHz", RowValue(card, "To"));
        Assert.Single(card.FindAll("line.target-line"));
    }

    [Fact]
    public void TheCoaxCardShowsTheCutoffOfTheFirstHigherMode()
    {
        IRenderedComponent<CoaxImpedanceCard> card = Render<CoaxImpedanceCard>();

        Assert.Equal("28.2746 GHz", RowValue(card, "TE₁₁ cutoff"));
    }

    [Fact]
    public async Task TheReactanceCardFindsTheCapacitorForAResonance()
    {
        IRenderedComponent<ReactanceCard> card = Render<ReactanceCard>();
        await LoadInputsAsync(card, new ShareValues { ["direction"] = "CapacitanceForResonance", ["frequency"] = "15.915494" });

        Assert.Equal("100 nF", RowValue(card, "C"));
    }

    [Fact]
    public async Task TheEmiFilterDischargesOnlyOneXCapacitorAtTheMainsSide()
    {
        // One 470 nF capacitor gives twice the resistance of two.
        IRenderedComponent<EmiFilterCard> card = Render<EmiFilterCard>();
        await LoadInputsAsync(card, new ShareValues { ["xAt"] = "MainsSide" });

        Assert.Equal("1.25874 MΩ", RowValue(card, "Discharge R max"));
        Assert.Equal("317.929 µA", RowValue(card, "Open neutral"));
    }

    [Fact]
    public async Task TheRcFilterWithALoadShowsTheShiftedCornerAndTheLoss()
    {
        // 1 kΩ and 1 nF with a 10 kΩ load: f_c = 1 / (2π · 909.1 Ω · 1 nF) = 175.07 kHz.
        IRenderedComponent<RcFilterCard> card = Render<RcFilterCard>();
        await LoadInputsAsync(card, new ShareValues { ["direction"] = "ComponentsToFrequency", ["load"] = "10" });

        Assert.Equal("175.07 kHz", RowValue(card, "Corner fc"));
        Assert.Equal("0.83 dB", RowValue(card, "Passband loss"));
    }

    [Fact]
    public async Task TheLcFilterCanStartWithASeriesElement()
    {
        IRenderedComponent<LcFilterCard> card = Render<LcFilterCard>();
        await LoadInputsAsync(card, new ShareValues { ["first"] = "Series", ["response"] = "Chebyshev", ["order"] = "4" });

        // The card joins the words of these labels with non-breaking spaces.
        Assert.Equal("99.2028 Ω", RowValue(card, "Load R"));
        Assert.StartsWith("1 series L", card.Find(".result-group td.label").TextContent);
    }

    [Fact]
    public async Task TheVswrCardShowsTheUncertaintyWithASecondPort()
    {
        IRenderedComponent<MismatchCard> card = Render<MismatchCard>();
        await LoadInputsAsync(card, new ShareValues { ["secondPort"] = "1.5" });

        Assert.Equal("0.60 dB", RowValue(card, "Highest"));
        Assert.Equal("-0.56 dB", RowValue(card, "Lowest"));
    }

    [Fact]
    public async Task ThePadCardDesignsAPadFrom75To50Ohm()
    {
        IRenderedComponent<AttenuatorPadCard> card = Render<AttenuatorPadCard>();
        await LoadInputsAsync(card, new ShareValues { ["topology"] = "Tee", ["impedance"] = "75", ["outputImpedance"] = "50", ["inputPower"] = "1" });

        // The exact column comes first.
        Assert.Equal("48.6335 Ω", RowValue(card, "Rs1", "Ω"));
        Assert.Equal("5.72 dB", RowValue(card, "Minimum loss"));
        Assert.Equal("100 mW", RowValue(card, "To the load"));
    }

    [Fact]
    public async Task ThePadCardRejectsAnAttenuationBelowTheMinimumLoss()
    {
        IRenderedComponent<AttenuatorPadCard> card = Render<AttenuatorPadCard>();
        await LoadInputsAsync(card, new ShareValues { ["attenuation"] = "3", ["impedance"] = "75", ["outputImpedance"] = "50" });

        Assert.Contains("minimum loss of 5.72 dB", card.Find(".message").TextContent);
    }

    [Fact]
    public void TheLMatchingCardShowsTheQOfEachSolution()
    {
        IRenderedComponent<LMatchingCard> card = Render<LMatchingCard>();

        Assert.Equal(4, card.FindAll(".result-group td.label").Count(label => label.TextContent == "Q"));
    }

    [Fact]
    public async Task TheFieldStrengthCardDoublesTheFieldOverAGroundPlane()
    {
        // 10 W, 6 dBi and 3 m give 11.52 V/m in free space.
        IRenderedComponent<FieldStrengthCard> card = Render<FieldStrengthCard>();
        await LoadInputsAsync(card, new ShareValues { ["propagation"] = "GroundPlane" });

        Assert.Equal("23.0393 V/m", RowValue(card, null, "V/m"));
    }

    [Fact]
    public async Task TheFieldStrengthCardWarnsInTheRadiatingNearFieldOfALargeAntenna()
    {
        // 1 GHz and D = 1 m: 2·D²/λ = 6.67 m, so 3 m is too close.
        IRenderedComponent<FieldStrengthCard> card = Render<FieldStrengthCard>();
        await LoadInputsAsync(card, new ShareValues { ["frequency"] = "1000", ["antennaSize"] = "1" });

        Assert.Contains("2·D²/λ (6.67128 m)", card.Find(".message").TextContent);
    }

    [Fact]
    public async Task ThePathLossCardSubtractsTheOtherLosses()
    {
        // 3 m at 1 GHz: FSPL = 42.0 dB, so 0 dBm with 0 dBi gives −42.0 dBm and −45.0 dBm with 3 dB more loss.
        IRenderedComponent<PathLossCard> card = Render<PathLossCard>();
        await LoadInputsAsync(card, new ShareValues { ["otherLoss"] = "3" });

        Assert.Equal("-44.99 dBm", RowValue(card, null, "dBm"));
    }

    [Fact]
    public async Task TheFarFieldCardNamesTheTransitionRegionOfASmallAntenna()
    {
        IRenderedComponent<FarFieldCard> card = Render<FarFieldCard>();
        await LoadInputsAsync(card, new ShareValues { ["antennaSize"] = "1", ["antennaSizeUnit"] = "cm", ["distance"] = "0.2" });

        Assert.Contains("transition region", card.Find("p.formula").TextContent);
        Assert.Contains("transition", card.Find("svg.region-chart").TextContent);
    }

    [Fact]
    public async Task TheTrapezoidCardUsesTheFasterOfTwoEdges()
    {
        // 1 ns rise and 0.5 ns fall from 10 to 90 %: the faster edge is 0.625 ns from 0 to 100 %.
        IRenderedComponent<TrapezoidCard> card = Render<TrapezoidCard>();
        await LoadInputsAsync(card, new ShareValues { ["fallTime"] = "0.5" });

        Assert.Equal("625 ps", RowValue(card, "Faster edge (0–100 %)"));
        Assert.Equal("509.296 MHz", RowValue(card, "f₂ (edge)"));
    }

    [Fact]
    public async Task TheTrapezoidCardTakesTheWholeEdgeDirectly()
    {
        IRenderedComponent<TrapezoidCard> card = Render<TrapezoidCard>();
        await LoadInputsAsync(card, new ShareValues { ["edges"] = "WholeEdge" });

        Assert.Equal("1 ns", RowValue(card, "Faster edge (0–100 %)"));
    }

    [Fact]
    public async Task TheRadiatedImmunityCardWarnsBelowOneWavelength()
    {
        // 80 MHz gives λ = 3.75 m, so 3 m is in the transition region.
        IRenderedComponent<RadiatedImmunityCard> card = Render<RadiatedImmunityCard>();
        await LoadInputsAsync(card, new ShareValues { ["frequency"] = "80", ["antennaVswr"] = "2" });

        Assert.Contains("below λ (3.74741 m)", card.Find(".message").TextContent);
        Assert.Equal("0.51 dB", RowValue(card, "Antenna mismatch"));
        Assert.Equal("18 V/m", RowValue(card, "Envelope peak (RMS)", "V/m"));
    }

    [Fact]
    public async Task TheNoiseFloorCardAddsTheLossInFront()
    {
        // 120 kHz and 10 dB give −113.18 dBm. A 3 dB loss in front makes it −110.18 dBm.
        IRenderedComponent<NoiseFloorCard> card = Render<NoiseFloorCard>();
        await LoadInputsAsync(card, new ShareValues { ["inputLoss"] = "3" });

        Assert.Equal("-110.18 dBm", RowValue(card, "Power"));
        Assert.Equal("C/D", card.Find("select").GetAttribute("value"));
    }

    [Fact]
    public void TheConductedImmunityCardShowsTheAveragePower()
    {
        IRenderedComponent<ConductedImmunityCard> card = Render<ConductedImmunityCard>();

        Assert.Equal("2.62751 W", RowValue(card, "Average"));
    }

    [Fact]
    public async Task TheLevelConverterFindsTheCarrierFromTheAveragePower()
    {
        // 0 dBm average power with 80 % AM: the carrier is 1.32 times lower, so −1.21 dBm and 105.78 dBµV.
        IRenderedComponent<LevelConverterCard> card = Render<LevelConverterCard>();
        await LoadInputsAsync(card, new ShareValues { ["amplitudeModulation"] = "1", ["modulationDepth"] = "80", ["valueIs"] = "Average" });

        Assert.Equal("-1.21 dBm", RowValue(card, null, "dBm"));
        Assert.Equal("105.78 dBµV", RowValue(card, null, "dBµV"));

        var averageRow = card.FindAll(".result-group tr").First(row => row.QuerySelector(".label")?.TextContent == "Average"
            && row.QuerySelector(".unit")!.TextContent.Trim() == "dBm");
        // The entered average is shown again, so it is marked as the input and not as a result.
        Assert.Contains("marked-input", averageRow.ClassName);
    }

    [Fact]
    public async Task TheLevelSumTakesTheNoiseOutOfAReading()
    {
        // 40 dB reading, 34 dB noise: the signal alone is 38.74 dB, 1.26 dB lower.
        IRenderedComponent<LevelSumCard> card = Render<LevelSumCard>();
        await LoadInputsAsync(card, new ShareValues { ["operation"] = "SubtractNoise" });

        Assert.Equal("38.74 dB", RowValue(card, "Signal alone"));
        Assert.Equal("1.26 dB", RowValue(card, "Correction"));
    }

    [Fact]
    public void TheDecibelRatioCardDoesNotCarryOverAValueThatFailed()
    {
        // 3500 dB is out of range. Switching to the power ratio must not read "3500" as a ratio,
        // but carry over the last valid value, 3 dB.
        IRenderedComponent<DecibelRatioCard> card = Render<DecibelRatioCard>();
        card.Find("input").Input("3500");

        Assert.Contains("outside the range", card.Find(".message").TextContent);

        card.Find("select").Change("PowerRatio");

        Assert.Equal("1.99526", card.Find("input").GetAttribute("value"));
        Assert.Equal("3.00 dB", RowValue(card, "", "dB"));
    }

    [Fact]
    public async Task TheDecibelRatioCardAcceptsATypographicMinus()
    {
        IRenderedComponent<DecibelRatioCard> card = Render<DecibelRatioCard>();
        await LoadInputsAsync(card, new ShareValues { ["value"] = "−3" });

        Assert.Equal("0.501187 ×", RowValue(card, "Power", "×"));
    }

    [Fact]
    public async Task TheWavelengthCardUsesTheExactVelocityFactorOfAPermittivity()
    {
        // εr = 2.25 gives VF = 2/3 exactly, so λ = 1.99862 m at 100 MHz, not 1.99872 m from the rounded 0.6667.
        IRenderedComponent<WavelengthCard> card = Render<WavelengthCard>();
        await LoadInputsAsync(card, new ShareValues { ["medium"] = "Cable", ["cable"] = "Custom", ["permittivity"] = "2.25" });

        var cableGroup = card.FindAll(".result-group").Single(group => group.QuerySelector("h3")!.TextContent.StartsWith("In cable"));
        var firstRow = cableGroup.QuerySelector("tr")!;

        Assert.Equal("1.99862", firstRow.QuerySelector(".value")!.TextContent.Trim());
        Assert.Equal("m", firstRow.QuerySelector(".unit")!.TextContent.Trim());
    }

    [Fact]
    public async Task TheDecouplingCardTakesTheCountFromALink()
    {
        // Four equal capacitors keep the self-resonance of one.
        IRenderedComponent<DecouplingCard> card = Render<DecouplingCard>();
        string singleResonance = RowValue(card, "C2");
        await LoadInputsAsync(card, new ShareValues { ["count2"] = "4" });

        Assert.Equal(singleResonance, RowValue(card, "C2"));
        Assert.DoesNotContain("count", card.Find(".message").TextContent);
    }

    [Fact]
    public async Task TheReactanceCardFindsTheInductorForAResonance()
    {
        IRenderedComponent<ReactanceCard> card = Render<ReactanceCard>();
        await LoadInputsAsync(card, new ShareValues { ["direction"] = "InductanceForResonance", ["frequency"] = "15.915494" });

        Assert.Equal("1 nH", RowValue(card, "L"));
        Assert.Single(card.FindAll("circle.dot"));
    }

    [Fact]
    public async Task TheReactanceCardHasNoResonanceWithoutAnInductor()
    {
        IRenderedComponent<ReactanceCard> card = Render<ReactanceCard>();
        await LoadInputsAsync(card, new ShareValues { ["inductance"] = "0" });

        Assert.Equal("∞ Hz", RowValue(card, "f₀ (none)"));
    }

    [Fact]
    public async Task TheEmiFilterCountsALeakagePerWindingTwice()
    {
        // 1 % of 10 mH for each winding is 200 µH in the loop: f = 1 / (2π·√(200 µH · 470 nF)) = 16.4156 kHz.
        IRenderedComponent<EmiFilterCard> card = Render<EmiFilterCard>();
        await LoadInputsAsync(card, new ShareValues { ["leakageBasis"] = "PerWinding" });

        Assert.Equal("16.4156 kHz", RowValue(card, "Diff. mode", "kHz"));
        Assert.Equal(2, card.FindAll("circle.dot").Count);
    }

    [Fact]
    public async Task TheRcFilterDesignsTheCapacitorWithTheLoad()
    {
        // 150 kHz with 1 kΩ and a 10 kΩ load: C = 1 / (2π · 150 kHz · 909.1 Ω) = 1.167 nF, E12 gives 1.2 nF.
        IRenderedComponent<RcFilterCard> card = Render<RcFilterCard>();
        await LoadInputsAsync(card, new ShareValues { ["load"] = "10" });

        Assert.Equal("1.16714 nF", RowValue(card, "C exact"));
        Assert.Equal("1.2 nF", RowValue(card, "C E12"));
    }

    [Fact]
    public async Task TheRcHighPassHasNoPassbandLossFromTheLoad()
    {
        IRenderedComponent<RcFilterCard> card = Render<RcFilterCard>();
        await LoadInputsAsync(card, new ShareValues { ["type"] = "HighPass", ["load"] = "10" });

        Assert.Equal("0.00 dB", RowValue(card, "Passband loss"));
    }

    [Fact]
    public async Task TheLcFilterKeepsTheDesignWithAnExtremeNeededFrequency()
    {
        IRenderedComponent<LcFilterCard> card = Render<LcFilterCard>();
        await LoadInputsAsync(card, new ShareValues { ["neededFrequency"] = "1e308", ["neededFrequencyUnit"] = "GHz" });

        Assert.Contains("outside the range", card.Find(".message").TextContent);
        Assert.NotEmpty(card.FindAll(".result-group"));
    }

    [Fact]
    public void TheVswrCardEmptiesTheFieldInsteadOfReinterpretingIt()
    {
        // VSWR 1 is a perfect match with an infinite return loss. "1" must not stay and become 1 dB.
        IRenderedComponent<MismatchCard> card = Render<MismatchCard>();
        card.Find("input").Input("1");
        card.Find("select").Change("ReturnLoss");

        Assert.Equal("", card.Find("input").GetAttribute("value"));
    }

    [Fact]
    public async Task ThePadCardMarksTheResistorWithTheMostPower()
    {
        IRenderedComponent<AttenuatorPadCard> card = Render<AttenuatorPadCard>();
        await LoadInputsAsync(card, new ShareValues { ["attenuation"] = "1", ["inputPower"] = "1" });

        var powerGroup = card.FindAll(".result-group").Single(group => group.QuerySelector("h3")!.TextContent.StartsWith("Power"));
        var marked = powerGroup.QuerySelectorAll("tr.marked-result").Select(row => row.QuerySelector(".label")!.TextContent).ToList();

        Assert.Equal(["Rs"], marked);
    }

    [Fact]
    public async Task TheFieldStrengthCardFindsThePowerForATargetField()
    {
        // 140 dBµV/m = 10 V/m at 3 m with 6 dBi: EIRP = (10 · 3)² / 30 = 30 W, so 7.54 W at the antenna.
        IRenderedComponent<FieldStrengthCard> card = Render<FieldStrengthCard>();
        await LoadInputsAsync(card, new ShareValues { ["direction"] = "FieldToPower", ["field"] = "140", ["fieldUnit"] = "dBµV/m" });

        Assert.Equal("7.53566 W", RowValue(card, "Transmit", "W"));
    }

    [Fact]
    public async Task TheFieldStrengthCardWarnsThatTheGroundPlaneIsOptimisticForThePower()
    {
        // Over a ground plane, a quarter of the power is enough, but only if the reflection adds in phase.
        IRenderedComponent<FieldStrengthCard> card = Render<FieldStrengthCard>();
        await LoadInputsAsync(card, new ShareValues { ["direction"] = "FieldToPower", ["field"] = "10", ["propagation"] = "GroundPlane" });

        Assert.Equal("1.88391 W", RowValue(card, "Transmit", "W"));
        Assert.Contains("lowest power", card.Find(".message").TextContent);
    }

    [Fact]
    public async Task TheFieldStrengthCardKeepsTheResultsWithAnExtremeFrequency()
    {
        IRenderedComponent<FieldStrengthCard> card = Render<FieldStrengthCard>();
        await LoadInputsAsync(card, new ShareValues { ["frequency"] = "1e303" });

        Assert.Contains("check is skipped", card.Find(".message").TextContent);
        Assert.Equal("11.5197 V/m", RowValue(card, null, "V/m"));
    }

    [Fact]
    public async Task ThePathLossCardWarnsBelowTheFraunhoferDistanceAndKeepsTheResult()
    {
        // 1 GHz and D = 1 m: 2·D²/λ = 6.67 m, so 3 m is too close for the Friis equation.
        IRenderedComponent<PathLossCard> card = Render<PathLossCard>();
        await LoadInputsAsync(card, new ShareValues { ["antennaSize"] = "1" });

        Assert.Contains("2·D²/λ", card.Find(".message").TextContent);
        Assert.Equal("41.99 dB", RowValue(card, "FSPL"));

        await LoadInputsAsync(card, new ShareValues { ["antennaSize"] = "abc" });

        Assert.Contains("antenna size", card.Find(".message").TextContent);
        Assert.Equal("41.99 dB", RowValue(card, "FSPL"));
    }

    [Fact]
    public void TheFarFieldCardNamesTheLimitsOfALargeAntenna()
    {
        // 1 GHz and D = 1 m: the reactive limit is 0.62·√(D³/λ) = 1.13 m, and the far field starts at 6.67 m.
        IRenderedComponent<FarFieldCard> card = Render<FarFieldCard>();

        Assert.Equal("1.13235 m", RowValue(card, "Reactive to 0.62·√(D³/λ)"));
        Assert.Contains("radiating near field", card.Find("p.formula").TextContent);
        Assert.Contains("2·D²/λ", card.Find("svg.region-chart").TextContent);
    }

    [Fact]
    public async Task TheAntennaFactorCardFindsTheGainOfADipole()
    {
        // 8.08 dB/m at 100 MHz and 50 Ω is a half-wave dipole with 2.15 dBi, which is 0 dBd.
        IRenderedComponent<AntennaFactorCard> card = Render<AntennaFactorCard>();
        await LoadInputsAsync(card, new ShareValues { ["direction"] = "AntennaFactorToGain", ["antennaFactor"] = "8.08" });

        Assert.Equal("2.15 dBi", RowValue(card, null, "dBi"));
        Assert.Equal("0.00 dBd", RowValue(card, null, "dBd"));
    }

    [Fact]
    public async Task TheTrapezoidCardNamesTheLimitOfTheEdgesInTheEnteredForm()
    {
        // 10 MHz and 50 %: the pulse is 50 ns, so a straight edge may take 40 ns from 10 to 90 %.
        IRenderedComponent<TrapezoidCard> card = Render<TrapezoidCard>();
        await LoadInputsAsync(card, new ShareValues { ["riseTime"] = "60" });

        Assert.Contains("at most 40 ns", card.Find(".message").TextContent);
    }

    [Fact]
    public async Task TheTrapezoidCardRejectsAnInfiniteFrequency()
    {
        IRenderedComponent<TrapezoidCard> card = Render<TrapezoidCard>();
        await LoadInputsAsync(card, new ShareValues { ["frequency"] = "1e308", ["frequencyUnit"] = "MHz" });

        Assert.Contains("outside the range", card.Find(".message").TextContent);
    }

    [Fact]
    public async Task TheTrapezoidCardKeepsTheResultsWithAnExtremeLevelFrequency()
    {
        // At 1e200 MHz, the envelope underflows to zero. The corners and the low levels must stay.
        IRenderedComponent<TrapezoidCard> card = Render<TrapezoidCard>();
        await LoadInputsAsync(card, new ShareValues { ["checkFrequency"] = "1e200" });

        Assert.Contains("too low", card.Find(".message").TextContent);
        Assert.Equal("6.3662 MHz", RowValue(card, "f₁ (pulse)"));
    }

    [Fact]
    public void TheTrapezoidCardShowsTheFundamentalBelowTheFlatEnvelope()
    {
        // 3.3 V at 50 %: the envelope is flat at 3.3 V (127.36 dBµV), the fundamental is 2 · 3.3 V / π (123.44 dBµV).
        IRenderedComponent<TrapezoidCard> card = Render<TrapezoidCard>();

        Assert.Equal("127.36 dBµV", RowValue(card, "Envelope below f₁"));
        Assert.Equal("123.44 dBµV", RowValue(card, "Fundamental"));
    }

    [Fact]
    public async Task TheReceiverCardAddsTheCorrections()
    {
        // 30 dBµV + 15 dB/m + 2 dB + 6 dB − 20 dB = 33 dBµV/m.
        IRenderedComponent<ReceiverCard> card = Render<ReceiverCard>();
        await LoadInputsAsync(card, new ShareValues
        {
            ["reading"] = "30", ["readingUnit"] = "dBµV", ["antennaFactor"] = "15", ["cableLoss"] = "2", ["attenuator"] = "6", ["preampGain"] = "20",
        });

        Assert.Equal("33.00 dBµV/m", RowValue(card, null, "dBµV/m"));
    }

    [Fact]
    public async Task TheReceiverCardDrawsAnExtremeBudgetWithoutHanging()
    {
        // Huge corrections that cancel each other gave an endless grid loop before.
        IRenderedComponent<ReceiverCard> card = Render<ReceiverCard>();
        await LoadInputsAsync(card, new ShareValues { ["antennaFactor"] = "1e20", ["cableLoss"] = "-1e20" });

        Assert.True(card.FindAll("svg line").Count < 100);
    }

    [Fact]
    public async Task TheNoiseFloorCardKeepsOtherChosenWithACisprBandwidth()
    {
        IRenderedComponent<NoiseFloorCard> card = Render<NoiseFloorCard>();
        card.Find("select").Change("");

        Assert.Equal("", card.Find("select").GetAttribute("value"));

        await LoadInputsAsync(card, new ShareValues { ["bandwidth"] = "9", ["bandwidthUnit"] = "kHz" });

        Assert.Equal("B", card.Find("select").GetAttribute("value"));
    }

    [Fact]
    public async Task ThePathLossCardStillChecksTheFieldRegionWithAnInvalidSize()
    {
        // 100 MHz at 1 m is below λ. With an invalid size, the check takes a small antenna and still warns.
        IRenderedComponent<PathLossCard> card = Render<PathLossCard>();
        await LoadInputsAsync(card, new ShareValues { ["frequency"] = "100", ["frequencyUnit"] = "MHz", ["distance"] = "1", ["antennaSize"] = "abc" });

        string message = card.Find(".message").TextContent;
        Assert.Contains("small antenna", message);
        Assert.Contains("below λ", message);
    }

    [Fact]
    public async Task TheFieldStrengthCardShowsTheGroundPlaneNoteTogetherWithTheRegionWarning()
    {
        // 80 MHz at 3 m is below λ, and the ground plane makes the required power optimistic. Both are shown.
        IRenderedComponent<FieldStrengthCard> card = Render<FieldStrengthCard>();
        await LoadInputsAsync(card, new ShareValues
        {
            ["direction"] = "FieldToPower", ["field"] = "10", ["propagation"] = "GroundPlane", ["frequency"] = "80",
        });

        string message = card.Find(".message").TextContent;
        Assert.Contains("below λ", message);
        Assert.Contains("lowest power", message);
    }

    [Fact]
    public async Task TheWaterfallKeepsAReadableGridForALargeBudget()
    {
        // A reading of 250 dBµV gives a budget from 0 to about 280 dB, which needs a step of 50 dB, not 200 dB.
        IRenderedComponent<ReceiverCard> card = Render<ReceiverCard>();
        await LoadInputsAsync(card, new ShareValues { ["reading"] = "250", ["readingUnit"] = "dBµV" });

        int gridLines = card.FindAll("svg line.grid").Count;
        Assert.InRange(gridLines, 5, 14);
    }

    private static Task LoadInputsAsync<TCard>(IRenderedComponent<TCard> card, ShareValues values)
        where TCard : Microsoft.AspNetCore.Components.IComponent, IShareableCard
    {
        return card.InvokeAsync(() => card.Instance.LoadInputs(values));
    }

    /// <summary>
    /// The value and the unit of the result row with the label, for example "629.37 kΩ".
    /// A label with an index like "Corner f_c" is shown with a subscript, so its text here is "Corner fc".
    /// </summary>
    private static string RowValue<TCard>(IRenderedComponent<TCard> card, string label)
        where TCard : Microsoft.AspNetCore.Components.IComponent
    {
        var row = card.FindAll(".result-group tr").Single(row => row.QuerySelector(".label")?.TextContent == label);
        return ValueAndUnit(row);
    }

    /// <summary>
    /// The first result row with the label and the unit. Rows without a label are found with null.
    /// </summary>
    private static string RowValue<TCard>(IRenderedComponent<TCard> card, string? label, string unit)
        where TCard : Microsoft.AspNetCore.Components.IComponent
    {
        var row = card.FindAll(".result-group tr").First(row =>
            row.QuerySelector(".label")?.TextContent == label && row.QuerySelector(".unit")!.TextContent.Trim() == unit);
        return ValueAndUnit(row);
    }

    private static string ValueAndUnit(AngleSharp.Dom.IElement row)
    {
        string value = row.QuerySelector(".value")!.TextContent.Trim();
        string unit = row.QuerySelector(".unit")!.TextContent.Trim();

        return $"{value} {unit}";
    }
}
