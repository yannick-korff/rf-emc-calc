using Bunit;
using Microsoft.Extensions.DependencyInjection;
using RfCalc.Web.Layout;

namespace RfCalc.Web.Tests;

public class NavigationShellTests : BunitContext
{
    public NavigationShellTests()
    {
        // The bar only registers its keys in the browser, which needs no answer in a test.
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<CardNavigator>();
    }

    [Fact]
    public void ThePathShowsTheSelectedCard()
    {
        IRenderedComponent<NavigationShell> bar = Render<NavigationShell>();
        CardNavigator navigator = Services.GetRequiredService<CardNavigator>();

        Assert.Equal("~/rf-emc-calc", PathText(bar));

        bar.InvokeAsync(() => navigator.SelectAsync("l-matching")).GetAwaiter().GetResult();

        Assert.Equal("~/rf-emc-calc/matching/l-matching", PathText(bar));
    }

    private static string PathText(IRenderedComponent<NavigationShell> bar)
    {
        return string.Concat(bar.Find(".nav-path").TextContent.Where(character => !char.IsWhiteSpace(character)));
    }
}
