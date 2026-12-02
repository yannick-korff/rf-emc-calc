using RfCalc.Core;

namespace RfCalc.Core.Tests;

/// <summary>
/// Tests for the small one-formula calculators: reactance, rise time, path loss,
/// propagation delay and far-field distance.
/// </summary>
public class SmallFormulaTests
{
    // ---------- Reactance and resonance ----------

    [Fact]
    public void OneNanohenryHasAbout0Point63OhmAt100Megahertz()
    {
        Assert.Equal(0.62832, Reactance.OfInductorOhm(100e6, 1e-9), 1e-5);
    }

    [Fact]
    public void HundredNanofaradHasAbout16MilliohmAt100Megahertz()
    {
        Assert.Equal(0.0159155, Reactance.OfCapacitorOhm(100e6, 100e-9), 1e-7);
    }

    [Fact]
    public void HundredNanofaradWithOneNanohenryResonatesAtAbout15Point9Megahertz()
    {
        double resonanceHz = Reactance.ResonanceFrequencyHz(1e-9, 100e-9);

        Assert.Equal(15.9155e6, resonanceHz, 1e2);
        Assert.Equal(0, Reactance.OfSeriesCircuitOhm(resonanceHz, 1e-9, 100e-9), 1e-12);
    }

    [Fact]
    public void AnIdealCapacitorWithoutEslHasNoResonance()
    {
        Assert.Equal(0, Reactance.OfInductorOhm(100e6, 0), 1e-12);
        Assert.Equal(Reactance.OfCapacitorOhm(100e6, 100e-9), Reactance.OfSeriesCircuitOhm(100e6, 0, 100e-9), 1e-12);
        Assert.True(double.IsPositiveInfinity(Reactance.ResonanceFrequencyHz(0, 100e-9)));
    }

    [Fact]
    public void ZeroCapacitanceIsAnOpenCircuit()
    {
        Assert.True(double.IsPositiveInfinity(Reactance.OfCapacitorOhm(100e6, 0)));
        Assert.True(double.IsPositiveInfinity(Reactance.OfSeriesCircuitOhm(100e6, 1e-9, 0)));
        Assert.True(double.IsPositiveInfinity(Reactance.ResonanceFrequencyHz(1e-9, 0)));
    }

    [Fact]
    public void NegativeValuesAreRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Reactance.OfCapacitorOhm(100e6, -1e-9));
        Assert.Throws<ArgumentOutOfRangeException>(() => Reactance.OfInductorOhm(100e6, -1e-9));
    }

    // ---------- Rise time and bandwidth ----------

    [Fact]
    public void OneNanosecondRiseTimeNeedsAbout350MegahertzBandwidth()
    {
        Assert.Equal(349.70e6, RiseTime.BandwidthHzFromRiseTime(1e-9), 1e4);
        Assert.Equal(500e6, RiseTime.KneeFrequencyHz(1e-9), 1e-3);
    }

    [Fact]
    public void A200MegahertzScopeHasAboutOnePoint75NanosecondRiseTime()
    {
        Assert.Equal(1.7485e-9, RiseTime.RiseTimeSecondFromBandwidth(200e6), 1e-13);
    }

    // ---------- Free-space path loss ----------

    [Fact]
    public void OneKilometerAtOneGigahertzIsAbout92Point45Decibel()
    {
        Assert.Equal(92.448, PathLoss.FreeSpaceDb(1000, 1e9), 1e-3);
    }

    [Fact]
    public void ThePathLossRisesBy20DecibelPerDecadeOfDistance()
    {
        double difference = PathLoss.FreeSpaceDb(100, 1e9) - PathLoss.FreeSpaceDb(10, 1e9);

        Assert.Equal(20, difference, 1e-9);
    }

    [Fact]
    public void TheReceivedPowerAddsBothGainsAndSubtractsTheLoss()
    {
        Assert.Equal(-60.45, PathLoss.ReceivedPowerDbm(20, 6, 6, 92.45), 1e-9);
    }

    // ---------- Propagation delay ----------

    [Fact]
    public void OneMeterInFreeSpaceTakesAbout3Point34Nanoseconds()
    {
        Assert.Equal(3.33564e-9, PropagationDelay.InFreeSpaceSecond(1), 1e-14);
    }

    [Fact]
    public void OneMeterOfSolidPeCableTakesAboutFiveNanoseconds()
    {
        Assert.Equal(5.05400e-9, PropagationDelay.InCableSecond(1, 0.66), 1e-13);
    }

    // ---------- Far-field distance ----------

    [Fact]
    public void AOneMeterAntennaAtOneGigahertzHasAFraunhoferDistanceOfAbout6Point7Meter()
    {
        double wavelength = Wavelength.InFreeSpaceMeter(1e9);

        Assert.Equal(6.6713, FarField.FraunhoferDistanceMeter(1, wavelength), 1e-4);
        Assert.Equal(6.6713, FarField.FarFieldStartDistanceMeter(1, wavelength), 1e-4);
    }

    [Fact]
    public void ForASmallAntennaTheFarFieldStartsAtOneWavelength()
    {
        double wavelength = Wavelength.InFreeSpaceMeter(100e6);

        Assert.Equal(wavelength, FarField.FarFieldStartDistanceMeter(0.1, wavelength), 1e-12);
    }
}
