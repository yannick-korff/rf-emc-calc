namespace RfCalc.Core;

/// <summary>
/// The E series of standard values for resistors and capacitors (IEC 60063): E6 with 20 %, E12 with 10 %,
/// E24 with 5 % and E96 with 1 % tolerance. Most ceramic capacitors come in E6 or E12.
/// </summary>
public enum ESeries
{
    E6,
    E12,
    E24,
    E96,
}

/// <summary>
/// Finds the standard value of a resistor or capacitor that is closest to a calculated value.
/// </summary>
/// <remarks>
/// The values of an E series are spaced evenly on a logarithmic scale, so "closest" means
/// the smallest ratio, not the smallest difference: 71 Ω is closer to 68 Ω than to 75 Ω.
/// The same values repeat in every decade, for example 4.7 Ω, 47 Ω and 470 Ω or 4.7 nF and 47 nF.
/// </remarks>
public static class StandardValue
{
    private static readonly double[] E6Values = [10, 15, 22, 33, 47, 68];

    private static readonly double[] E12Values = [10, 12, 15, 18, 22, 27, 33, 39, 47, 56, 68, 82];

    private static readonly double[] E24Values =
    [
        10, 11, 12, 13, 15, 16, 18, 20, 22, 24, 27, 30,
        33, 36, 39, 43, 47, 51, 56, 62, 68, 75, 82, 91,
    ];

    private static readonly double[] E96Values =
    [
        100, 102, 105, 107, 110, 113, 115, 118, 121, 124, 127, 130,
        133, 137, 140, 143, 147, 150, 154, 158, 162, 165, 169, 174,
        178, 182, 187, 191, 196, 200, 205, 210, 215, 221, 226, 232,
        237, 243, 249, 255, 261, 267, 274, 280, 287, 294, 301, 309,
        316, 324, 332, 340, 348, 357, 365, 374, 383, 392, 402, 412,
        422, 432, 442, 453, 464, 475, 487, 499, 511, 523, 536, 549,
        562, 576, 590, 604, 619, 634, 649, 665, 681, 698, 715, 732,
        750, 768, 787, 806, 825, 845, 866, 887, 909, 931, 953, 976,
    ];

    public static double Nearest(double value, ESeries series)
    {
        Guard.Positive(value);

        double[] values = series switch
        {
            ESeries.E6 => E6Values,
            ESeries.E12 => E12Values,
            ESeries.E24 => E24Values,
            _ => E96Values,
        };

        // Scale the value into the decade of the table, for example 71.15 Ω to 711.5 for E96 (100 to 1000).
        double tableStart = values[0];
        double decadeFactor = Math.Pow(10, Math.Floor(Math.Log10(value / tableStart)));
        double scaledValue = value / decadeFactor;

        // The first value of the next decade is a candidate too, for example 100 for 97 in E24.
        IEnumerable<double> candidates = values.Append(tableStart * 10);
        double nearest = candidates.MinBy(candidate => Math.Abs(Math.Log(candidate / scaledValue)));

        return nearest * decadeFactor;
    }
}
