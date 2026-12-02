using RfCalc.Web;

namespace RfCalc.Web.Tests;

public class CardNavigatorTests
{
    [Theory]
    [InlineData("https://example.org/rf-emc-calc/", null, null)]
    [InlineData("https://example.org/rf-emc-calc/#lc-filter", "lc-filter", null)]
    [InlineData("https://example.org/rf-emc-calc/#lc-filter?type=BandPass&order=3", "lc-filter", "type=BandPass&order=3")]
    [InlineData("https://example.org/rf-emc-calc/?utm=1#coax", "coax", null)]
    [InlineData("https://example.org/rf-emc-calc/#lc-filter?", "lc-filter", "")]
    public void TheAddressGivesTheCardAndItsInputs(string address, string? expectedCardId, string? expectedInputs)
    {
        (string? cardId, string? inputs) = CardNavigator.ReadAddress(address);

        Assert.Equal(expectedCardId, cardId);
        Assert.Equal(expectedInputs, inputs);
    }
}
