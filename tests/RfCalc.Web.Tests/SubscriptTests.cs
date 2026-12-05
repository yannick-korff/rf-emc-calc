using RfCalc.Web.Components;

namespace RfCalc.Web.Tests;

public class SubscriptTests
{
    [Fact]
    public void AnIndexAfterAnUnderscoreIsLowered()
    {
        var parts = Subscript.Split("Corner f_c");

        Assert.Equal([("Corner f", false), ("c", true)], parts);
    }

    [Fact]
    public void TheIndexEndsAtTheFirstCharacterThatIsNotALetterOrDigit()
    {
        var parts = Subscript.Split("R ∥ R_L, 0.5/t_r");

        Assert.Equal([("R ∥ R", false), ("L", true), (", 0.5/t", false), ("r", true)], parts);
    }

    [Theory]
    [InlineData("Load R")]
    [InlineData("a _ b")]
    [InlineData("end_")]
    public void ATextWithoutAnIndexStaysAsItIs(string text)
    {
        var parts = Subscript.Split(text);

        Assert.Equal([(text, false)], parts);
    }
}
