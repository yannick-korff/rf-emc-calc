namespace RfCalc.Core;

/// <summary>
/// The two common forms of a resistive attenuator with three resistors.
/// </summary>
public enum PadTopology
{
    /// <summary>
    /// One series resistor between two shunt resistors, shaped like the letter π.
    /// </summary>
    Pi,

    /// <summary>
    /// Two series resistors with one shunt resistor in the middle, shaped like the letter T.
    /// </summary>
    Tee,
}

/// <summary>
/// The resistors of an attenuator: the series resistor and the shunt resistor.
/// A π pad has one series and two shunt resistors, a T pad two series and one shunt resistor.
/// </summary>
public sealed class PadResistors
{
    public PadResistors(PadTopology topology, double seriesOhm, double shuntOhm)
    {
        Topology = topology;
        SeriesOhm = seriesOhm;
        ShuntOhm = shuntOhm;
    }

    public PadTopology Topology { get; }

    public double SeriesOhm { get; }

    public double ShuntOhm { get; }
}

/// <summary>
/// Designs and checks a symmetric resistive attenuator (pad), which lowers a signal by a fixed
/// amount and is matched on both sides to the impedance Z₀.
/// </summary>
/// <remarks>
/// A single series resistor would also attenuate, but the impedance would no longer be Z₀,
/// so there would be reflections. Three resistors keep both sides matched.
/// With the voltage ratio K = 10^(A / 20), the resistors are:
/// π pad: series = Z₀ · (K² − 1) / (2K), shunt = Z₀ · (K + 1) / (K − 1).
/// T pad: series = Z₀ · (K − 1) / (K + 1), shunt = Z₀ · 2K / (K² − 1).
/// </remarks>
public static class AttenuatorPad
{
    public static PadResistors Design(PadTopology topology, double attenuationDb, double impedanceOhm)
    {
        Guard.Positive(attenuationDb);
        Guard.Positive(impedanceOhm);

        double k = Decibel.ToAmplitudeRatio(attenuationDb);

        return topology == PadTopology.Pi
            ? new PadResistors(topology, impedanceOhm * (k * k - 1) / (2 * k), impedanceOhm * (k + 1) / (k - 1))
            : new PadResistors(topology, impedanceOhm * (k - 1) / (k + 1), impedanceOhm * 2 * k / (k * k - 1));
    }

    /// <summary>
    /// The input impedance of the pad when its output is terminated with Z₀.
    /// For the exact resistors, it equals Z₀. For rounded resistors, it deviates a little.
    /// </summary>
    public static double InputImpedanceOhm(PadResistors resistors, double impedanceOhm)
    {
        Guard.Positive(impedanceOhm);

        double series = resistors.SeriesOhm;
        double shunt = resistors.ShuntOhm;

        return resistors.Topology == PadTopology.Pi
            ? Parallel(shunt, series + Parallel(shunt, impedanceOhm))
            : series + Parallel(shunt, series + impedanceOhm);
    }

    /// <summary>
    /// The insertion loss in a Z₀ system: how much lower the voltage at the load is
    /// with the pad than without it. For the exact resistors, it equals the designed attenuation.
    /// </summary>
    public static double InsertionLossDb(PadResistors resistors, double impedanceOhm)
    {
        double inputImpedance = InputImpedanceOhm(resistors, impedanceOhm);

        // A source with the EMF 1 V and the impedance Z₀. Without the pad, the load gets 0.5 V.
        double inputVoltage = inputImpedance / (impedanceOhm + inputImpedance);
        double outputVoltage = inputVoltage * VoltageTransfer(resistors, impedanceOhm);

        return Decibel.FromAmplitudeRatio(0.5 / outputVoltage);
    }

    /// <summary>
    /// The ratio of the output voltage to the input voltage with Z₀ at the output.
    /// </summary>
    private static double VoltageTransfer(PadResistors resistors, double impedanceOhm)
    {
        double series = resistors.SeriesOhm;
        double shunt = resistors.ShuntOhm;

        if (resistors.Topology == PadTopology.Pi)
        {
            // The input shunt resistor does not matter here, because the input voltage is set.
            double outputSide = Parallel(shunt, impedanceOhm);
            return outputSide / (series + outputSide);
        }

        // T pad: first divider from the input to the middle, then from the middle to the load.
        double middle = Parallel(shunt, series + impedanceOhm);
        double toMiddle = middle / (series + middle);
        double toLoad = impedanceOhm / (series + impedanceOhm);

        return toMiddle * toLoad;
    }

    private static double Parallel(double first, double second)
    {
        return first * second / (first + second);
    }
}
