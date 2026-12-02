using RfCalc.Core;

namespace RfCalc.Core.Tests;

public class PadAndCoaxTests
{
    // ---------- Attenuator pad ----------

    [Theory]
    [InlineData(PadTopology.Pi, 10, 71.15, 96.25)]
    [InlineData(PadTopology.Tee, 10, 25.97, 35.14)]
    [InlineData(PadTopology.Pi, 6, 37.35, 150.48)]
    [InlineData(PadTopology.Tee, 6, 16.61, 66.93)]
    public void ThePadsHaveTheKnownResistorValuesAt50Ohm(PadTopology topology, double attenuationDb, double expectedSeries, double expectedShunt)
    {
        PadResistors resistors = AttenuatorPad.Design(topology, attenuationDb, 50);

        Assert.Equal(expectedSeries, resistors.SeriesOhm, 1e-2);
        Assert.Equal(expectedShunt, resistors.ShuntOhm, 1e-2);
    }

    [Theory]
    [InlineData(PadTopology.Pi, 3)]
    [InlineData(PadTopology.Pi, 20)]
    [InlineData(PadTopology.Tee, 3)]
    [InlineData(PadTopology.Tee, 20)]
    public void ThePadIsMatchedAndHasTheDesignedAttenuation(PadTopology topology, double attenuationDb)
    {
        PadResistors resistors = AttenuatorPad.Design(topology, attenuationDb, 50);

        Assert.Equal(50, AttenuatorPad.InputImpedanceOhm(resistors, 50), 1e-9);
        Assert.Equal(attenuationDb, AttenuatorPad.InsertionLossDb(resistors, 50), 1e-9);
    }

    [Fact]
    public void ZeroDecibelIsRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => AttenuatorPad.Design(PadTopology.Pi, 0, 50));
    }

    // ---------- Standard resistors ----------

    [Theory]
    [InlineData(71.15, ESeries.E24, 68)]
    [InlineData(96.25, ESeries.E24, 100)]
    [InlineData(25.97, ESeries.E24, 27)]
    [InlineData(4.8, ESeries.E24, 4.7)]
    [InlineData(71.15, ESeries.E96, 71.5)]
    [InlineData(96.25, ESeries.E96, 95.3)]
    [InlineData(150.48, ESeries.E96, 150)]
    public void TheNearestStandardValueIsFound(double value, ESeries series, double expected)
    {
        Assert.Equal(expected, StandardResistor.Nearest(value, series), 1e-9);
    }

    // ---------- Coaxial line ----------

    [Fact]
    public void ADiameterRatioOf3Point49WithSolidPeGives50Ohm()
    {
        double ratio = CoaxialLine.DiameterRatio(50, 2.25);

        Assert.Equal(3.4903, ratio, 1e-4);
        Assert.Equal(50, CoaxialLine.CharacteristicImpedanceOhm(1, ratio, 2.25), 1e-9);
    }

    [Fact]
    public void WithAirADiameterRatioOf2Point3Gives50Ohm()
    {
        Assert.Equal(2.3010, CoaxialLine.DiameterRatio(50, 1), 1e-4);
    }

    [Fact]
    public void A50OhmCableWithSolidPeHasAbout100PicofaradAnd250NanohenryPerMeter()
    {
        Assert.Equal(100.07e-12, CoaxialLine.CapacitancePerMeterFarad(50, 2.25), 0.01e-12);
        Assert.Equal(250.17e-9, CoaxialLine.InductancePerMeterHenry(50, 2.25), 0.01e-9);
    }

    [Fact]
    public void TheOuterDiameterMustBeLargerThanTheInner()
    {
        Assert.False(CoaxialLine.IsValidGeometry(3, 3));
        Assert.Throws<ArgumentOutOfRangeException>(() => CoaxialLine.CharacteristicImpedanceOhm(3, 1, 2.25));
    }
}
