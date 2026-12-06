using CalcKit.Testing;

namespace RfCalc.Web.Tests;

/// <summary>
/// This calculator for the contract tests of calc-kit, which run through the small classes in ContractTests.cs.
/// </summary>
public sealed class TestedCalculator : ICalculatorUnderTest
{
    public static CalcKitOptions Options => CalculatorApp.Options;

    public static string WebProject => "src/RfCalc.Web";

    public static string FirstCard => "coax";

    public static string SecondCard => "rc-filter";

    public static IReadOnlyList<(string Query, string CardId)> Searches => [("vswr", "vswr"), ("LC FILTER", "lc-filter"), ("filter design", "lc-filter")];

    public static string EnumValueExample => "BandPass";
}
