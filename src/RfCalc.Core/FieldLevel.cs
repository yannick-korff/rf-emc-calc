namespace RfCalc.Core;

/// <summary>
/// Converts field strengths between linear units and the logarithmic units
/// that are common in EMC: dBµV/m for the electric and dBµA/m for the magnetic field.
/// </summary>
public static class FieldLevel
{
    private const double OneMicro = 1e-6;

    public static double ToDecibelMicrovoltPerMeter(double voltPerMeter)
    {
        return Decibel.FromAmplitudeRatio(voltPerMeter / OneMicro);
    }

    public static double FromDecibelMicrovoltPerMeter(double decibelMicrovoltPerMeter)
    {
        return Decibel.ToAmplitudeRatio(decibelMicrovoltPerMeter) * OneMicro;
    }

    public static double ToDecibelMicroamperePerMeter(double amperePerMeter)
    {
        return Decibel.FromAmplitudeRatio(amperePerMeter / OneMicro);
    }
}
