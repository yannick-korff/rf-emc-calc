namespace RfCalc.Core;

/// <summary>
/// Calculates the thermal noise floor of a receiver.
/// </summary>
/// <remarks>
/// Every resistor at the temperature T delivers the noise power k·T·B into a matched load.
/// At the reference temperature of 290 K, this is −173.98 dBm per hertz of bandwidth.
/// The receiver adds its own noise, which the noise figure NF describes. Thus:
/// noise floor [dBm] = −173.98 + 10·lg(B / Hz) + NF [dB].
///
/// With a preamplifier in front, the noise figures combine with the Friis formula:
/// F = F₁ + (F₂ − 1) / G₁, all values linear. A preamplifier with enough gain hides
/// the noise of the receiver, so the noise figure of the chain is close to that of the preamplifier.
/// </remarks>
public static class ThermalNoise
{
    /// <summary>
    /// The Boltzmann constant in J/K. The value is exact by definition of the kelvin.
    /// </summary>
    public const double BoltzmannConstant = 1.380649e-23;

    /// <summary>
    /// The reference temperature for noise figures in kelvin, as defined by the IEEE.
    /// </summary>
    public const double ReferenceTemperatureKelvin = 290;

    private const double WattPerMilliwatt = 1e-3;

    /// <summary>
    /// The noise power per hertz at 290 K in dBm/Hz, about −173.98 dBm/Hz.
    /// </summary>
    public static double DensityDbmPerHz =>
        Decibel.FromPowerRatio(BoltzmannConstant * ReferenceTemperatureKelvin / WattPerMilliwatt);

    /// <summary>
    /// The noise power in the bandwidth without the noise of the receiver, k·T·B in dBm.
    /// </summary>
    public static double PowerDbm(double bandwidthHz)
    {
        Guard.Positive(bandwidthHz);
        return DensityDbmPerHz + Decibel.FromPowerRatio(bandwidthHz);
    }

    /// <summary>
    /// The noise floor of a receiver with the given noise figure, referred to its input.
    /// </summary>
    public static double NoiseFloorDbm(double bandwidthHz, double noiseFigureDb)
    {
        Guard.NotNegative(noiseFigureDb);
        return PowerDbm(bandwidthHz) + noiseFigureDb;
    }

    /// <summary>
    /// The equivalent noise temperature T = T₀ · (F − 1). A noise figure of 3 dB is about 290 K.
    /// </summary>
    public static double NoiseTemperatureKelvin(double noiseFigureDb)
    {
        Guard.NotNegative(noiseFigureDb);
        return ReferenceTemperatureKelvin * (Decibel.ToPowerRatio(noiseFigureDb) - 1);
    }

    /// <summary>
    /// The noise figure of a chain with a passive loss in front, for example the cable from the antenna.
    /// At 290 K, a loss L has the noise figure L and the gain 1/L, so the Friis formula gives F = L · F_chain,
    /// and in dB the loss simply adds to the noise figure.
    /// </summary>
    public static double WithInputLossDb(double chainNoiseFigureDb, double inputLossDb)
    {
        Guard.NotNegative(chainNoiseFigureDb);
        Guard.NotNegative(inputLossDb);

        return chainNoiseFigureDb + inputLossDb;
    }

    /// <summary>
    /// The noise figure of a preamplifier followed by a receiver, with the Friis formula.
    /// </summary>
    public static double CascadeNoiseFigureDb(double preampNoiseFigureDb, double preampGainDb, double receiverNoiseFigureDb)
    {
        Guard.NotNegative(preampNoiseFigureDb);
        Guard.Finite(preampGainDb);
        Guard.NotNegative(receiverNoiseFigureDb);

        double preampFactor = Decibel.ToPowerRatio(preampNoiseFigureDb);
        double receiverFactor = Decibel.ToPowerRatio(receiverNoiseFigureDb);
        double preampGain = Decibel.ToPowerRatio(preampGainDb);

        return Decibel.FromPowerRatio(preampFactor + (receiverFactor - 1) / preampGain);
    }
}
