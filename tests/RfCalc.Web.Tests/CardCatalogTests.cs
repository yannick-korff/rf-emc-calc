using RfCalc.Web;

namespace RfCalc.Web.Tests;

public class CardCatalogTests
{
    [Fact]
    public void EveryCardHasItsOwnId()
    {
        IEnumerable<string> duplicates = CardCatalog.All
            .GroupBy(entry => entry.Id)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key);

        Assert.Empty(duplicates);
    }

    [Fact]
    public void EveryCardBelongsToAKnownGroup()
    {
        IEnumerable<string> unknownGroups = CardCatalog.All
            .Select(entry => entry.Group)
            .Where(group => !CardCatalog.Groups.Contains(group));

        Assert.Empty(unknownGroups);
    }

    [Fact]
    public void TheNumberKeysReachEveryGroup()
    {
        // The keys 1 to 9 jump to the groups, so there can be at most nine.
        Assert.InRange(CardCatalog.Groups.Count, 1, 9);
    }

    [Theory]
    [InlineData("vswr", "vswr")]
    [InlineData("LC FILTER", "lc-filter")]
    [InlineData("filter design", "lc-filter")]
    public void TheSearchFindsCardsByTitleIdOrGroup(string query, string expectedId)
    {
        Assert.Contains(CardCatalog.Search(query), entry => entry.Id == expectedId);
    }

    [Fact]
    public void AnEmptySearchFindsAllCards()
    {
        Assert.Equal(CardCatalog.All.Count, CardCatalog.Search("  ").Count);
    }
}
