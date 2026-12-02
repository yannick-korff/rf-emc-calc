namespace RfCalc.Core;

/// <summary>
/// Calculates the loss between two antennas in free space with the Friis equation.
/// </summary>
/// <remarks>
/// The free-space path loss is FSPL = 20·lg(4π·d / λ). It is no real loss, because the power
/// just spreads over a larger sphere. In practical units, FSPL = 20·lg(d / m) + 20·lg(f / Hz) − 147.55 dB.
/// The received power is the transmit power plus both antenna gains minus the path loss.
/// The formula only applies in the far field of both antennas.
/// </remarks>
public static class PathLoss
{
    public static double FreeSpaceDb(double distanceMeter, double frequencyHz)
    {
        Guard.Positive(distanceMeter);
        double wavelength = Wavelength.InFreeSpaceMeter(frequencyHz);

        return Decibel.FromAmplitudeRatio(4 * Math.PI * distanceMeter / wavelength);
    }

    public static double ReceivedPowerDbm(double transmitPowerDbm, double transmitGainDbi, double receiveGainDbi, double pathLossDb)
    {
        Guard.Finite(transmitPowerDbm);
        Guard.Finite(transmitGainDbi);
        Guard.Finite(receiveGainDbi);
        Guard.Finite(pathLossDb);

        return transmitPowerDbm + transmitGainDbi + receiveGainDbi - pathLossDb;
    }
}
