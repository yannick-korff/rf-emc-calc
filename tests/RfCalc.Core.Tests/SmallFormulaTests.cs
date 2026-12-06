using RfCalc.Core;

namespace RfCalc.Core.Tests;

/// <summary>
/// Tests for the small one-formula calculators: rise time, path loss,
/// propagation delay and far-field distance.
/// </summary>
public class SmallFormulaTests
{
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
