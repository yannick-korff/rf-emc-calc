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

        // A π pad has its shunt resistors at the ends, a T pad its series resistors.
        double outer = topology == PadTopology.Pi ? expectedShunt : expectedSeries;
        double middle = topology == PadTopology.Pi ? expectedSeries : expectedShunt;

        Assert.Equal(outer, resistors.InputOhm, 1e-2);
        Assert.Equal(middle, resistors.MiddleOhm, 1e-2);
        Assert.Equal(outer, resistors.OutputOhm, 1e-2);
    }

    [Theory]
    [InlineData(PadTopology.Pi)]
    [InlineData(PadTopology.Tee)]
    public void APadBetween75And50OhmIsMatchedOnBothSides(PadTopology topology)
    {
        PadResistors resistors = AttenuatorPad.Design(topology, 10, 75, 50);

        Assert.Equal(75, AttenuatorPad.InputImpedanceOhm(resistors, 50), 1e-9);
        Assert.Equal(50, AttenuatorPad.OutputImpedanceOhm(resistors, 75), 1e-9);
        Assert.Equal(10, AttenuatorPad.TransducerLossDb(resistors, 75, 50), 1e-9);
    }

    [Fact]
    public void TheTeePadFrom75To50OhmHasTheKnownResistors()
    {
        // 10 dB: N = 10, R_p = 2·√(10 · 75 · 50) / 9 = 43.03 Ω, R_s1 = 75 · 11/9 − R_p, R_s2 = 50 · 11/9 − R_p.
        PadResistors resistors = AttenuatorPad.Design(PadTopology.Tee, 10, 75, 50);

        Assert.Equal(48.63, resistors.InputOhm, 1e-2);
        Assert.Equal(43.03, resistors.MiddleOhm, 1e-2);
        Assert.Equal(18.08, resistors.OutputOhm, 1e-2);
    }

    [Fact]
    public void TheMinimumLossFrom75To50OhmIs5Point72Decibel()
    {
        // r = 1.5: 20·lg(√1.5 + √0.5) = 5.72 dB. Below it, a resistor would have to be negative.
        Assert.Equal(5.7195, AttenuatorPad.MinimumAttenuationDb(75, 50), 1e-4);
        Assert.Equal(0, AttenuatorPad.MinimumAttenuationDb(50, 50), 1e-12);
        Assert.Throws<ArgumentOutOfRangeException>(() => AttenuatorPad.Design(PadTopology.Pi, 5, 75, 50));
    }

    [Fact]
    public void TheInputShuntOfATenDecibelPiPadTakesAboutHalfThePower()
    {
        // 1 W into a 10 dB π pad at 50 Ω: 0.1 W reaches the load, the rest heats the resistors.
        PadResistors resistors = AttenuatorPad.Design(PadTopology.Pi, 10, 50);
        (double input, double middle, double output, double load) = AttenuatorPad.PowerWatt(resistors, 1, 50);

        Assert.Equal(0.1, load, 1e-9);
        Assert.Equal(1, input + middle + output + load, 1e-12);
        Assert.Equal(0.5195, input, 1e-3);
        Assert.Equal(0.3286, middle, 1e-3);
        Assert.Equal(0.0519, output, 1e-3);
    }

    [Fact]
    public void ThePiPadFrom75To50OhmHasTheKnownResistors()
    {
        // 10 dB: N = 10, R_s = 4.5 · √(75 · 50 / 10) = 87.14 Ω, then the two shunt resistors.
        PadResistors resistors = AttenuatorPad.Design(PadTopology.Pi, 10, 75, 50);

        Assert.Equal(207.4, resistors.InputOhm, 0.1);
        Assert.Equal(87.14, resistors.MiddleOhm, 0.01);
        Assert.Equal(77.11, resistors.OutputOhm, 0.01);
    }

    [Fact]
    public void InAOneDecibelPadTheMiddleResistorTakesTheMostPower()
    {
        // 1 dB π at 50 Ω with 1 W: the input shunt takes 0.0575 W, the series resistor 0.1025 W.
        (double input, double middle, double output, double load) = AttenuatorPad.PowerWatt(AttenuatorPad.Design(PadTopology.Pi, 1, 50), 1, 50);

        Assert.Equal(0.0575, input, 1e-4);
        Assert.Equal(0.1025, middle, 1e-4);
        Assert.Equal(1, input + middle + output + load, 1e-12);
    }

    [Theory]
    [InlineData(PadTopology.Pi, 160)]
    [InlineData(PadTopology.Pi, 320)]
    [InlineData(PadTopology.Tee, 320)]
    public void TheLoadPowerStaysRightAtAHighAttenuation(PadTopology topology, double attenuationDb)
    {
        // 1 W in, so the load gets 10^(−A/10) W. Subtracting from 1 W would lose this completely.
        (_, _, _, double load) = AttenuatorPad.PowerWatt(AttenuatorPad.Design(topology, attenuationDb, 50), 1, 50);

        Assert.Equal(1, load / Math.Pow(10, -attenuationDb / 10), 1e-6);
    }

    [Fact]
    public void RoundedResistorsChangeTheAttenuationAndTheInputImpedance()
    {
        // 10 dB π pad with E24 values: 100 Ω to ground and 68 Ω in series.
        var rounded = new PadResistors(PadTopology.Pi, 100, 68, 100);

        Assert.Equal(9.63, AttenuatorPad.TransducerLossDb(rounded, 50), 1e-2);
        Assert.Equal(50.33, AttenuatorPad.InputImpedanceOhm(rounded, 50), 1e-2);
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
        Assert.Equal(attenuationDb, AttenuatorPad.TransducerLossDb(resistors, 50), 1e-9);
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
        Assert.Equal(expected, StandardValue.Nearest(value, series), 1e-9);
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
