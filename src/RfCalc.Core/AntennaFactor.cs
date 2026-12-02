namespace RfCalc.Core;

/// <summary>
/// Converts between the antenna factor and the antenna gain.
/// </summary>
/// <remarks>
/// The antenna factor is the ratio of the field strength at the antenna to the voltage at its
/// output: AF = E / U. It follows from the effective aperture A = G · λ² / 4π of the antenna.
/// The antenna receives the power P = S · A = E² / Z₀ · G · λ² / 4π, which gives the voltage
/// U = √(P · Z) across the impedance Z. Thus:
/// AF = (1 / λ) · √(4π · Z₀ / (Z · G)).
/// In dB and at 50 Ω, this becomes the well-known rule AF [dB/m] = 20·lg(f / MHz) − G [dBi] − 29.77.
/// </remarks>
public static class AntennaFactor
{
    public static double FromGainDbi(double frequencyHz, double gainDbi, double impedanceOhm)
    {
        Guard.Finite(gainDbi);

        return GainIndependentTermDb(frequencyHz, impedanceOhm) - gainDbi;
    }

    public static double ToGainDbi(double frequencyHz, double antennaFactorDbPerMeter, double impedanceOhm)
    {
        Guard.Finite(antennaFactorDbPerMeter);

        return GainIndependentTermDb(frequencyHz, impedanceOhm) - antennaFactorDbPerMeter;
    }

    /// <summary>
    /// The part of the formula that does not depend on the gain: 20·lg(1/λ) + 10·lg(4π · Z₀ / Z).
    /// Antenna factor and gain in dB always add up to this value, which makes the conversion
    /// work the same way in both directions.
    /// </summary>
    private static double GainIndependentTermDb(double frequencyHz, double impedanceOhm)
    {
        Guard.Positive(impedanceOhm);

        double wavelength = Wavelength.InFreeSpaceMeter(frequencyHz);
        double apertureRatio = 4 * Math.PI * PhysicalConstants.FreeSpaceImpedance / impedanceOhm;

        return Decibel.FromAmplitudeRatio(1 / wavelength) + Decibel.FromPowerRatio(apertureRatio);
    }
}
