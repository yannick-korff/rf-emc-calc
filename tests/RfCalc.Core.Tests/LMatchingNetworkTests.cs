using RfCalc.Core;

namespace RfCalc.Core.Tests;

public class LMatchingNetworkTests
{
    [Theory]
    [InlineData(200, -100, 100, 2)]   // R above the source: only the shunt at the load works
    [InlineData(100, 50, 50, 2)]
    [InlineData(25, 0, 50, 2)]        // R below the source and |Z|² < Z₀·R: only the shunt at the source works
    [InlineData(12, 30, 50, 4)]       // R below the source and |Z|² > Z₀·R: both arrangements work
    [InlineData(12, -30, 50, 4)]
    [InlineData(10, -20, 50, 2)]      // |Z|² = Z₀·R: the shunt element alone is enough, and both arrangements give it
    [InlineData(50, 30, 50, 2)]       // R matches: the series element alone, or a shunt and a series element
    public void EverySolutionMatchesTheLoadToTheSource(double resistance, double reactance, double source, int expectedCount)
    {
        IReadOnlyList<LMatchingSolution> solutions = LMatchingNetwork.Design(resistance, reactance, source);

        Assert.Equal(expectedCount, solutions.Count);

        foreach (LMatchingSolution solution in solutions)
        {
            var inputImpedance = LMatchingNetwork.InputImpedance(solution, resistance, reactance);

            Assert.Equal(source, inputImpedance.Real, 1e-9);
            Assert.Equal(0, inputImpedance.Imaginary, 1e-9);
        }
    }

    [Fact]
    public void ThePozarExampleGivesTheKnownComponentValues()
    {
        // Pozar, Microwave Engineering, example 5.1: 200 − j100 Ω to 100 Ω at 500 MHz
        IReadOnlyList<LMatchingSolution> solutions = LMatchingNetwork.Design(200, -100, 100);

        LumpedElement firstShunt = LumpedElement.ForShuntSusceptance(solutions[0].ShuntSusceptanceSiemens, 500e6)!;
        LumpedElement firstSeries = LumpedElement.ForSeriesReactance(solutions[0].SeriesReactanceOhm, 500e6)!;
        LumpedElement secondShunt = LumpedElement.ForShuntSusceptance(solutions[1].ShuntSusceptanceSiemens, 500e6)!;
        LumpedElement secondSeries = LumpedElement.ForSeriesReactance(solutions[1].SeriesReactanceOhm, 500e6)!;

        Assert.Equal(ElementKind.Capacitor, firstShunt.Kind);
        Assert.Equal(0.92e-12, firstShunt.Value, 0.01e-12);
        // Pozar gives 38.8 nH, because the book rounds x to 1.22. The exact x = 1.2247 gives 38.98 nH.
        Assert.Equal(ElementKind.Inductor, firstSeries.Kind);
        Assert.Equal(38.98e-9, firstSeries.Value, 0.01e-9);

        Assert.Equal(ElementKind.Inductor, secondShunt.Kind);
        Assert.Equal(46.1e-9, secondShunt.Value, 0.1e-9);
        // Pozar gives 2.61 pF for the same reason, exactly it is 2.599 pF.
        Assert.Equal(ElementKind.Capacitor, secondSeries.Kind);
        Assert.Equal(2.599e-12, secondSeries.Value, 0.001e-12);
    }

    [Fact]
    public void ALoadWithTheRightResistanceCanBeMatchedWithTheSeriesElementAlone()
    {
        IReadOnlyList<LMatchingSolution> solutions = LMatchingNetwork.Design(50, 30, 50);
        LMatchingSolution seriesOnly = solutions.Single(solution => solution.ShuntSusceptanceSiemens == 0);
        LMatchingSolution withShunt = solutions.Single(solution => solution.ShuntSusceptanceSiemens != 0);

        Assert.Equal(-30, seriesOnly.SeriesReactanceOhm, 1e-12);
        Assert.Null(LumpedElement.ForShuntSusceptance(seriesOnly.ShuntSusceptanceSiemens, 100e6));

        // The other way: a shunt C of 2·X / |Z|² across the load, then the same reactance again in series.
        Assert.Equal(ShuntPosition.AtLoad, withShunt.ShuntPosition);
        Assert.Equal(60.0 / 3400, withShunt.ShuntSusceptanceSiemens, 1e-12);
        Assert.Equal(30, withShunt.SeriesReactanceOhm, 1e-9);
    }

    [Fact]
    public void AMatchedLoadNeedsNoElements()
    {
        LMatchingSolution solution = Assert.Single(LMatchingNetwork.Design(50, 0, 50));

        Assert.Equal(0, solution.SeriesReactanceOhm, 1e-12);
        Assert.Equal(0, solution.ShuntSusceptanceSiemens, 1e-12);
    }

    [Theory]
    [InlineData(50.0000001, 30, 2)]
    [InlineData(49.9999999, 30, 2)]
    [InlineData(50.0000001, 0, 1)]   // matched, no elements
    [InlineData(49.9999999, 0, 1)]
    public void ALoadThatOnlyDiffersByRoundingGetsNoHugeShuntElement(double resistance, double reactance, int expectedCount)
    {
        // B would be about 3e-11 S, which is an inductor of 47.7 H at 100 MHz. On both sides of 50 Ω,
        // the series element alone is found, and with a reactance the regular solution with a real shunt element.
        IReadOnlyList<LMatchingSolution> solutions = LMatchingNetwork.Design(resistance, reactance, 50);

        Assert.Equal(expectedCount, solutions.Count);

        foreach (LMatchingSolution solution in solutions)
        {
            Assert.True(solution.ShuntSusceptanceSiemens == 0 || Math.Abs(solution.ShuntSusceptanceSiemens * 50) > 1e-3);
            Assert.Equal(50, LMatchingNetwork.InputImpedance(solution, resistance, reactance).Real, 1e-5);
        }
    }

    [Theory]
    [InlineData(1e14, 0)]
    [InlineData(1, 1e8)]
    public void AVeryLargeLoadStillGetsARealNetwork(double resistance, double reactance)
    {
        // The shunt element is tiny here, but needed. Every solution must give 50 Ω.
        IReadOnlyList<LMatchingSolution> solutions = LMatchingNetwork.Design(resistance, reactance, 50);

        Assert.NotEmpty(solutions);

        foreach (LMatchingSolution solution in solutions)
        {
            System.Numerics.Complex input = LMatchingNetwork.InputImpedance(solution, resistance, reactance);

            Assert.Equal(50, input.Real, 1e-3);
            Assert.Equal(0, input.Imaginary, 1e-3);
        }
    }

    [Fact]
    public void BothArrangementsGiveTheKnownComponentsForTheDefaultLoad()
    {
        // 12 − j30 Ω on 50 Ω at 100 MHz. Each set was checked separately with Z_in = 50 Ω.
        IReadOnlyList<LMatchingSolution> solutions = LMatchingNetwork.Design(12, -30, 50);
        var components = solutions
            .Select(solution => (
                solution.ShuntPosition,
                Series: LumpedElement.ForSeriesReactance(solution.SeriesReactanceOhm, 100e6)!,
                Shunt: LumpedElement.ForShuntSusceptance(solution.ShuntSusceptanceSiemens, 100e6)!))
            .ToList();

        Assert.Equal(4, components.Count);
        AssertComponents(components[0], ShuntPosition.AtLoad, ElementKind.Inductor, 68.46e-9, ElementKind.Inductor, 84.44e-9);
        AssertComponents(components[1], ShuntPosition.AtLoad, ElementKind.Capacitor, 37.00e-12, ElementKind.Inductor, 41.21e-9);
        AssertComponents(components[2], ShuntPosition.AtSource, ElementKind.Inductor, 81.73e-9, ElementKind.Capacitor, 56.64e-12);
        AssertComponents(components[3], ShuntPosition.AtSource, ElementKind.Inductor, 13.76e-9, ElementKind.Inductor, 44.72e-9);
    }

    private static void AssertComponents(
        (ShuntPosition Position, LumpedElement Series, LumpedElement Shunt) actual,
        ShuntPosition position,
        ElementKind seriesKind,
        double seriesValue,
        ElementKind shuntKind,
        double shuntValue)
    {
        Assert.Equal(position, actual.Position);
        Assert.Equal(seriesKind, actual.Series.Kind);
        Assert.Equal(seriesValue, actual.Series.Value, seriesValue * 1e-3);
        Assert.Equal(shuntKind, actual.Shunt.Kind);
        Assert.Equal(shuntValue, actual.Shunt.Value, shuntValue * 1e-3);
    }

    [Theory]
    [InlineData(200, -100, 100)]
    [InlineData(12, -30, 50)]
    public void ThePathStartsAtTheLoadAndEndsAtTheSource(double resistance, double reactance, double source)
    {
        foreach (LMatchingSolution solution in LMatchingNetwork.Design(resistance, reactance, source))
        {
            IReadOnlyList<System.Numerics.Complex> path = LMatchingNetwork.ImpedancePath(solution, resistance, reactance, pointsPerElement: 10);

            Assert.Equal(21, path.Count);
            Assert.Equal(resistance, path[0].Real, 1e-9);
            Assert.Equal(reactance, path[0].Imaginary, 1e-9);
            Assert.Equal(source, path[^1].Real, 1e-9);
            Assert.Equal(0, path[^1].Imaginary, 1e-9);
        }
    }

    [Fact]
    public void ASeriesElementKeepsTheResistanceConstant()
    {
        // 12 − j30 Ω on 50 Ω: the series element is at the load, so the first half of the path keeps R = 12 Ω.
        LMatchingSolution solution = LMatchingNetwork.Design(12, -30, 50).First(solution => solution.ShuntPosition == ShuntPosition.AtSource);
        IReadOnlyList<System.Numerics.Complex> path = LMatchingNetwork.ImpedancePath(solution, 12, -30, pointsPerElement: 10);

        for (int index = 0; index <= 10; index++)
        {
            Assert.Equal(12, path[index].Real, 1e-9);
        }
    }

    [Fact]
    public void APureReactanceCannotBeMatched()
    {
        Assert.False(LMatchingNetwork.CanMatch(0, 50));
        Assert.Throws<ArgumentOutOfRangeException>(() => LMatchingNetwork.Design(0, 50, 50));
    }
}
