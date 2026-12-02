using RfCalc.Core;

namespace RfCalc.Core.Tests;

public class LMatchingNetworkTests
{
    [Theory]
    [InlineData(200, -100, 100)]   // R above the source, shunt at the load
    [InlineData(100, 50, 50)]
    [InlineData(10, -20, 50)]      // R below the source, shunt at the source
    [InlineData(25, 0, 50)]
    [InlineData(12, 30, 50)]
    public void EverySolutionMatchesTheLoadToTheSource(double resistance, double reactance, double source)
    {
        IReadOnlyList<LMatchingSolution> solutions = LMatchingNetwork.Design(resistance, reactance, source);

        Assert.Equal(2, solutions.Count);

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
    public void ALoadWithTheRightResistanceOnlyNeedsTheReactanceCompensated()
    {
        IReadOnlyList<LMatchingSolution> solutions = LMatchingNetwork.Design(50, 30, 50);

        Assert.Single(solutions);
        Assert.Equal(-30, solutions[0].SeriesReactanceOhm, 1e-12);
        Assert.Equal(0, solutions[0].ShuntSusceptanceSiemens, 1e-12);
        Assert.Null(LumpedElement.ForShuntSusceptance(solutions[0].ShuntSusceptanceSiemens, 100e6));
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
        LMatchingSolution solution = LMatchingNetwork.Design(12, -30, 50)[0];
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
