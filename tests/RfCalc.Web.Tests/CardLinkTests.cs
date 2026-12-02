using RfCalc.Web;

namespace RfCalc.Web.Tests;

public class CardLinkTests
{
    [Theory]
    [InlineData("https://example.org/rf-emc-calc/", null, null)]
    [InlineData("https://example.org/rf-emc-calc/#lc-filter", "lc-filter", null)]
    [InlineData("https://example.org/rf-emc-calc/#lc-filter?type=BandPass&order=3", "lc-filter", "type=BandPass&order=3")]
    [InlineData("https://example.org/rf-emc-calc/?utm=1#coax", "coax", null)]
    [InlineData("https://example.org/rf-emc-calc/#lc-filter?", "lc-filter", "")]
    public void TheAddressGivesTheCardAndItsInputs(string address, string? expectedCardId, string? expectedInputs)
    {
        (string? cardId, string? inputs) = CardLink.Read(address);

        Assert.Equal(expectedCardId, cardId);
        Assert.Equal(expectedInputs, inputs);
    }

    [Fact]
    public void AHashHoldsTheCardAndOptionallyItsInputs()
    {
        Assert.Equal("coax", CardLink.Hash("coax"));
        Assert.Equal("coax?innerDiameter=2", CardLink.Hash("coax", new ShareValues { ["innerDiameter"] = "2" }));
    }

    [Fact]
    public void AHashCanBeReadBack()
    {
        string hash = CardLink.Hash("lc-filter", new ShareValues { ["type"] = "BandPass", ["order"] = "3" });

        (string? cardId, string? inputs) = CardLink.Read("https://example.org/#" + hash);

        Assert.Equal("lc-filter", cardId);
        Assert.Equal("BandPass", ShareValues.Parse(inputs!).Get("type", ""));
    }
}
