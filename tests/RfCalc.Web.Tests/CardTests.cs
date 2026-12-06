using Bunit;
using CalcKit.Testing;
using Microsoft.AspNetCore.Components;

namespace RfCalc.Web.Tests;

/// <summary>
/// The contract renders every card of the catalog. Here come the links that once broke a card of this calculator.
/// </summary>
public class CardTests : CardContract<TestedCalculator>
{
    [Theory]
    [InlineData("field-strength", "powerUnit=dB%C2%B5V")]
    [InlineData("receiver", "readingUnit=dB%C2%B5A")]
    [InlineData("rc-filter", "type=BandPass")]
    [InlineData("wavelength", "frequency=1e300&frequencyUnit=GHz")]
    [InlineData("coax", "innerDiameter=1e-310")]
    [InlineData("rise-time", "direction=BandwidthToRiseTime&bandwidth=1e-310&bandwidthUnit=Hz")]
    [InlineData("db-sum", "operation=SubtractNoise&first=1e-17&second=0")]
    public void ExtremeLinksDoNotBreakTheCard(string cardId, string inputs)
    {
        CardEntry entry = CalculatorApp.Catalog.Find(cardId)!;
        IRenderedComponent<DynamicComponent> card = RenderCard(entry);

        LoadInputs(card, ShareValues.Parse(inputs));

        AssertNoBrokenNumber(card, $"{cardId}: {inputs}");
    }
}
