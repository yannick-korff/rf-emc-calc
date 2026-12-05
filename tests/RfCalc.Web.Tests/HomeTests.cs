using Bunit;
using Microsoft.Extensions.DependencyInjection;
using RfCalc.Web.Pages;

namespace RfCalc.Web.Tests;

public class HomeTests : BunitContext
{
    public HomeTests()
    {
        // The page only reads the pins and the clipboard, which need no answer in a test.
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<CardNavigator>();
    }

    [Fact]
    public void EveryCardIsOnThePageWithItsTitleAsHeading()
    {
        IRenderedComponent<Home> page = Render<Home>();

        foreach (CardEntry entry in CardCatalog.All)
        {
            var headings = page.FindAll($"#{entry.Id} h2");

            Assert.Single(headings);
            Assert.Equal(entry.Title, headings[0].TextContent.Trim());
        }
    }

    [Fact]
    public void AClickIntoACardSelectsItAndOnlyIt()
    {
        IRenderedComponent<Home> page = Render<Home>();

        page.Find("#coax").Click();
        page.Find("#rc-filter").Click();

        Assert.Contains("selected", page.Find("#rc-filter").ClassList);
        Assert.DoesNotContain("selected", page.Find("#coax").ClassList);
        Assert.Single(page.FindAll(".card-slot.selected"));
    }

    [Fact]
    public void TheTabTitleNamesTheSelectedCard()
    {
        IRenderedComponent<Home> page = Render<Home>();
        CardNavigator navigator = Services.GetRequiredService<CardNavigator>();

        Assert.Equal("RF EMC Calc – RF and EMC calculators in the browser", navigator.PageTitle);

        page.Find("#coax").Click();

        string coaxTitle = CardCatalog.All.Single(entry => entry.Id == "coax").Title;
        Assert.Equal($"{coaxTitle} – RF EMC Calc", navigator.PageTitle);
    }

    [Theory]
    [InlineData("Copy link to")]
    [InlineData("Share")]
    [InlineData("Pin")]
    public void TheButtonsOfACardSelectItToo(string buttonLabelStart)
    {
        IRenderedComponent<Home> page = Render<Home>();

        page.FindAll("#coax .card-tool")
            .Single(button => button.GetAttribute("aria-label")!.StartsWith(buttonLabelStart))
            .Click();

        Assert.Equal("coax", page.Find(".card-slot.selected").Id);
    }

    [Theory]
    [InlineData("#coax .card input")]
    [InlineData("#coax .card-tool[aria-label^='Share']")]
    [InlineData("#coax .card-tool[aria-label^='Copy link to']")]
    public void TheAddressNamesOnlyTheSelectedCard(string clickedElement)
    {
        IRenderedComponent<Home> page = Render<Home>();

        page.Find(clickedElement).Click();

        // Also after "share", the address is …/#coax and not the link with all inputs.
        var addressChange = JSInterop.Invocations["history.replaceState"].Last();
        Assert.Equal("#coax", addressChange.Arguments[2]);
    }
}
