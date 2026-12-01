using RfCalc.Core;

namespace RfCalc.Core.Tests;

public class TransmitChainTests
{
    [Fact]
    public void TenWattWith6DbiAt3MeterGivesAbout11Point52VoltPerMeter()
    {
        var chain = TransmitChain.FromTransmitPower(transmitPowerWatt: 10, cableLossDb: 0, gainDbi: 6, distanceMeter: 3);

        Assert.Equal(10, chain.AntennaInputPowerWatt, 1e-12);
        Assert.Equal(39.811, chain.EirpWatt, 0.001);
        Assert.Equal(11.520, chain.ElectricFieldVoltPerMeter, 0.001);
    }

    [Fact]
    public void ThreeDecibelCableLossHalvesThePowerAtTheAntenna()
    {
        var chain = TransmitChain.FromTransmitPower(transmitPowerWatt: 10, cableLossDb: 3.0103, gainDbi: 0, distanceMeter: 1);

        Assert.Equal(5, chain.AntennaInputPowerWatt, 1e-4);
    }

    [Fact]
    public void TenVoltPerMeterAt3MeterWith6DbiAnd1DecibelLossNeedsAbout9Point49Watt()
    {
        var chain = TransmitChain.ForTargetField(electricFieldVoltPerMeter: 10, cableLossDb: 1, gainDbi: 6, distanceMeter: 3);

        // EIRP = (10 · 3)² / 30 = 30 W, at the antenna 30 W / 10^0.6, at the amplifier 1 dB more.
        Assert.Equal(30, chain.EirpWatt, 1e-9);
        Assert.Equal(7.5357, chain.AntennaInputPowerWatt, 1e-4);
        Assert.Equal(9.4868, chain.TransmitPowerWatt, 1e-4);
    }

    [Fact]
    public void BothDirectionsGiveTheSameChain()
    {
        var forward = TransmitChain.FromTransmitPower(transmitPowerWatt: 25, cableLossDb: 2, gainDbi: 8, distanceMeter: 3);
        var reverse = TransmitChain.ForTargetField(forward.ElectricFieldVoltPerMeter, cableLossDb: 2, gainDbi: 8, distanceMeter: 3);

        Assert.Equal(forward.TransmitPowerWatt, reverse.TransmitPowerWatt, 1e-9);
        Assert.Equal(forward.EirpWatt, reverse.EirpWatt, 1e-9);
        Assert.Equal(forward.MagneticFieldAmperePerMeter, reverse.MagneticFieldAmperePerMeter, 1e-12);
        Assert.Equal(forward.PowerDensityWattPerSquareMeter, reverse.PowerDensityWattPerSquareMeter, 1e-12);
    }

    [Fact]
    public void TheErpIs2Point15DecibelBelowTheEirp()
    {
        var chain = TransmitChain.FromTransmitPower(transmitPowerWatt: 1, cableLossDb: 0, gainDbi: 0, distanceMeter: 1);

        Assert.Equal(-2.15, Decibel.FromPowerRatio(chain.ErpWatt / chain.EirpWatt), 1e-12);
    }

    [Fact]
    public void AnInfiniteCableLossIsRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => TransmitChain.FromTransmitPower(10, double.PositiveInfinity, 0, 3));
    }
}
