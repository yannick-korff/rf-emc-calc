using RfCalc.Core;

namespace RfCalc.Web.Tests;

public class LevelUnitShareValuesTests
{
    [Fact]
    public void ALevelUnitMustBeOneOfTheOfferedUnits()
    {
        LevelUnit[] powerUnits = [LevelUnit.Watt, LevelUnit.DecibelMilliwatt];
        ShareValues parsed = ShareValues.Parse($"power=dBm&voltage={Uri.EscapeDataString("dBµV")}");

        Assert.Equal("dBm", parsed.GetLevelUnit("power", "W", powerUnits));
        Assert.Equal("W", parsed.GetLevelUnit("voltage", "W", powerUnits));
    }
}
