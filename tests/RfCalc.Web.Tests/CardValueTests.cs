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

    private static Task LoadInputsAsync<TCard>(IRenderedComponent<TCard> card, ShareValues values)
        where TCard : Microsoft.AspNetCore.Components.IComponent, IShareableCard
    {
        return card.InvokeAsync(() => card.Instance.LoadInputs(values));
    }

    /// <summary>
    /// The value and the unit of the result row with the label, for example "629.37 kΩ".
    /// </summary>
    private static string RowValue<TCard>(IRenderedComponent<TCard> card, string label)
        where TCard : Microsoft.AspNetCore.Components.IComponent
    {
        var row = card.FindAll(".result-group tr").Single(row => row.QuerySelector(".label")?.TextContent == label);
        string value = row.QuerySelector(".value")!.TextContent.Trim();
        string unit = row.QuerySelector(".unit")!.TextContent.Trim();

        return $"{value} {unit}";
    }
}
