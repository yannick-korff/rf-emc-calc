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
/// The three resistors of an attenuator from the input to the output.
/// A π pad has a shunt, a series and a shunt resistor, a T pad a series, a shunt and a series resistor.
/// </summary>
public sealed class PadResistors
{
    public PadResistors(PadTopology topology, double inputOhm, double middleOhm, double outputOhm)
    {
        Topology = topology;
        InputOhm = inputOhm;
        MiddleOhm = middleOhm;
        OutputOhm = outputOhm;
    }

    public PadTopology Topology { get; }

    /// <summary>
    /// The resistor at the input: the input shunt resistor of a π pad, the input series resistor of a T pad.
    /// </summary>
    public double InputOhm { get; }

    /// <summary>
    /// The resistor in the middle: the series resistor of a π pad, the shunt resistor of a T pad.
    /// </summary>
    public double MiddleOhm { get; }

    /// <summary>
    /// The resistor at the output: the output shunt resistor of a π pad, the output series resistor of a T pad.
    /// </summary>
    public double OutputOhm { get; }
}

/// <summary>
/// Designs and checks a resistive attenuator (pad), which lowers a signal by a fixed amount and is
/// matched to the impedance Z₁ at its input and Z₂ at its output.
/// </summary>
/// <remarks>
/// A single series resistor would also attenuate, but the impedance would no longer match,
/// so there would be reflections. Three resistors keep both sides matched. With the power ratio
/// N = 10^(A / 10), the resistors are (Reference Data for Radio Engineers, chapter on attenuators):
///
/// T pad: shunt R₃ = 2·√(N·Z₁·Z₂) / (N − 1), series R₁ = Z₁·(N + 1) / (N − 1) − R₃ and R₂ the same with Z₂.
/// π pad: series R₃ = (N − 1) / 2 · √(Z₁·Z₂ / N), shunt R₁ = 1 / ((N + 1) / (Z₁·(N − 1)) − 1 / R₃) and R₂ the same with Z₂.
///
/// For Z₁ = Z₂, they become the symmetric pads of the usual tables. For Z₁ ≠ Z₂, a pad needs more than the
/// attenuation of the minimum loss pad, 20·lg(√r + √(r − 1)) with r = Z_high / Z_low, for example 5.72 dB
/// from 75 Ω to 50 Ω. Below it, one resistor would have to be negative.
/// </remarks>
public static class AttenuatorPad
{
    /// <summary>
    /// The lowest attenuation that a pad between two different impedances can have.
    /// It is 0 dB for equal impedances.
    /// </summary>
    public static double MinimumAttenuationDb(double inputImpedanceOhm, double outputImpedanceOhm)
    {
        Guard.Positive(inputImpedanceOhm);
        Guard.Positive(outputImpedanceOhm);

        double ratio = Math.Max(inputImpedanceOhm, outputImpedanceOhm) / Math.Min(inputImpedanceOhm, outputImpedanceOhm);
        return Decibel.FromAmplitudeRatio(Math.Sqrt(ratio) + Math.Sqrt(ratio - 1));
    }

    public static PadResistors Design(PadTopology topology, double attenuationDb, double inputImpedanceOhm, double outputImpedanceOhm)
    {
        Guard.Positive(attenuationDb);
        Guard.Positive(inputImpedanceOhm);
        Guard.Positive(outputImpedanceOhm);

        double n = Decibel.ToPowerRatio(attenuationDb);
        double z1 = inputImpedanceOhm;
        double z2 = outputImpedanceOhm;

        PadResistors resistors;

        if (topology == PadTopology.Tee)
        {
            double shunt = 2 * Math.Sqrt(n * z1 * z2) / (n - 1);
            resistors = new PadResistors(topology, z1 * (n + 1) / (n - 1) - shunt, shunt, z2 * (n + 1) / (n - 1) - shunt);
        }
        else
        {
            double series = (n - 1) / 2 * Math.Sqrt(z1 * z2 / n);
            resistors = new PadResistors(topology, PiShunt(n, z1, series), series, PiShunt(n, z2, series));
        }

        // Below the minimum loss, one resistor gets negative. Exactly at it, the shunt resistor
        // of a π pad gets infinite and the series resistor of a T pad zero, which is an L pad.
        if (!IsBuildable(resistors))
        {
            throw new ArgumentOutOfRangeException(nameof(attenuationDb), attenuationDb,
                "The attenuation is below the minimum loss for these impedances.");
        }

        return resistors;
    }

    /// <summary>
    /// The symmetric pad, matched to the same impedance on both sides.
    /// </summary>
    public static PadResistors Design(PadTopology topology, double attenuationDb, double impedanceOhm)
    {
        return Design(topology, attenuationDb, impedanceOhm, impedanceOhm);
    }

    /// <summary>
    /// The impedance at the input when the output is terminated with Z₂.
    /// For the exact resistors, it equals Z₁. For rounded resistors, it deviates a little.
    /// </summary>
    public static double InputImpedanceOhm(PadResistors resistors, double outputImpedanceOhm)
    {
        Guard.Positive(outputImpedanceOhm);

        (double a, double b, double c, double d) = Chain(resistors);
        return (a * outputImpedanceOhm + b) / (c * outputImpedanceOhm + d);
    }

    /// <summary>
    /// The impedance at the output when the input is driven from Z₁.
    /// </summary>
    public static double OutputImpedanceOhm(PadResistors resistors, double inputImpedanceOhm)
    {
        Guard.Positive(inputImpedanceOhm);

        (double a, double b, double c, double d) = Chain(resistors);
        return (d * inputImpedanceOhm + b) / (c * inputImpedanceOhm + a);
    }

    /// <summary>
    /// The transducer loss between a source with Z₁ and a load with Z₂: how much less power reaches
    /// the load than the source could deliver. For the exact resistors, it equals the designed attenuation.
    /// Between equal impedances, it is also the insertion loss. Between different ones, the insertion loss
    /// against a direct connection is lower by the mismatch loss of that connection.
    /// </summary>
    public static double TransducerLossDb(PadResistors resistors, double inputImpedanceOhm, double outputImpedanceOhm)
    {
        Guard.Positive(inputImpedanceOhm);
        Guard.Positive(outputImpedanceOhm);

        (double a, double b, double c, double d) = Chain(resistors);
        double z1 = inputImpedanceOhm;
        double z2 = outputImpedanceOhm;

        // Source voltage divided by load voltage, then the transducer loss |Vs / VL|² · Z₂ / (4 · Z₁).
        double voltageRatio = a + b / z2 + c * z1 + d * z1 / z2;
        return Decibel.FromPowerRatio(voltageRatio * voltageRatio * z2 / (4 * z1));
    }

    public static double TransducerLossDb(PadResistors resistors, double impedanceOhm)
    {
        return TransducerLossDb(resistors, impedanceOhm, impedanceOhm);
    }

    /// <summary>
    /// The power in each resistor from the input to the output, when the input power goes into the pad
    /// and the output is terminated with Z₂. The rest of the power reaches the load.
    /// </summary>
    /// <remarks>
    /// The resistors are walked from the load back to the input, starting with 1 V at the load.
    /// On this way, the voltages and currents only grow by additions, so a high attenuation does not
    /// lose precision by subtracting nearly equal numbers. At the end, all powers are scaled to the input power.
    /// </remarks>
    public static (double Input, double Middle, double Output, double Load) PowerWatt(
        PadResistors resistors, double inputPowerWatt, double outputImpedanceOhm)
    {
        Guard.Positive(inputPowerWatt);
        Guard.Positive(outputImpedanceOhm);

        double voltage = 1;
        double current = voltage / outputImpedanceOhm;
        double loadPower = voltage * current;

        double inputPower;
        double middlePower;
        double outputPower;

        if (resistors.Topology == PadTopology.Pi)
        {
            // Output shunt, then the series resistor, then the input shunt.
            outputPower = voltage * voltage / resistors.OutputOhm;
            current += voltage / resistors.OutputOhm;
            middlePower = current * current * resistors.MiddleOhm;
            voltage += current * resistors.MiddleOhm;
            inputPower = voltage * voltage / resistors.InputOhm;
            current += voltage / resistors.InputOhm;
        }
        else
        {
            // Output series resistor, then the shunt, then the input series resistor.
            outputPower = current * current * resistors.OutputOhm;
            voltage += current * resistors.OutputOhm;
            middlePower = voltage * voltage / resistors.MiddleOhm;
            current += voltage / resistors.MiddleOhm;
            inputPower = current * current * resistors.InputOhm;
            voltage += current * resistors.InputOhm;
        }

        double scale = inputPowerWatt / (voltage * current);
        return (inputPower * scale, middlePower * scale, outputPower * scale, loadPower * scale);
    }

    private static double PiShunt(double n, double impedanceOhm, double seriesOhm)
    {
        return 1 / ((n + 1) / (impedanceOhm * (n - 1)) - 1 / seriesOhm);
    }

    private static bool IsBuildable(PadResistors resistors)
    {
        return IsResistor(resistors.InputOhm) && IsResistor(resistors.MiddleOhm) && IsResistor(resistors.OutputOhm);

        static bool IsResistor(double ohm) => double.IsFinite(ohm) && ohm > 0;
    }

    /// <summary>
    /// The ABCD matrix of the pad: a series resistor is [1, R; 0, 1], a shunt resistor [1, 0; 1/R, 1].
    /// </summary>
    private static (double A, double B, double C, double D) Chain(PadResistors resistors)
    {
        bool isPi = resistors.Topology == PadTopology.Pi;
        (double a, double b, double c, double d) = (1, 0, 0, 1);

        foreach ((double ohm, bool isShunt) in new[]
        {
            (resistors.InputOhm, isPi),
            (resistors.MiddleOhm, !isPi),
            (resistors.OutputOhm, isPi),
        })
        {
            if (isShunt)
            {
                // [a, b; c, d] · [1, 0; 1/R, 1]
                (a, c) = (a + b / ohm, c + d / ohm);
            }
            else
            {
                // [a, b; c, d] · [1, R; 0, 1]
                (b, d) = (a * ohm + b, c * ohm + d);
            }
        }

        return (a, b, c, d);
    }
}
