using RfCalc.Web.Cards;

namespace RfCalc.Web.Tests;

/// <summary>
/// The warning that the cards with far-field formulas share.
/// </summary>
public class FieldRegionWarningTests
{
    [Fact]
    public void TheReactiveLimitOfALargeAntennaIsNamed()
    {
        // 1 GHz and D = 1 m: the reactive near field reaches 0.62 · √(1 / 0.2998) = 1.132 m, not λ/2π = 4.8 cm.
        string? warning = FieldRegionWarning.For(0.5, 1e9, 1);

        Assert.NotNull(warning);
        Assert.Contains("reactive near field, below 1.13", warning);
    }

    [Fact]
    public void ASmallAntennaBelowOneWavelengthIsInTheTransitionRegion()
    {
        // 100 MHz gives λ = 3 m and λ/2π = 0.48 m.
        Assert.Contains("below λ (2.99792 m)", FieldRegionWarning.For(1, 100e6, null));
    }

    [Fact]
    public void ALargeAntennaBelowTheFraunhoferDistanceIsNamed()
    {
        Assert.Contains("2·D²/λ (6.67128 m)", FieldRegionWarning.For(3, 1e9, 1));
    }

    [Fact]
    public void TheFarFieldGivesNoWarning()
    {
        Assert.Null(FieldRegionWarning.For(10, 1e9, 1));
        Assert.Null(FieldRegionWarning.For(3, 1e9, null));
    }
}
