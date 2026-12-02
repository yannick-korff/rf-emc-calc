using Bunit;
using Microsoft.Extensions.DependencyInjection;
using RfCalc.Web;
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
}
