namespace RfCalc.Core;

/// <summary>
/// The spectrum of a periodic trapezoidal signal, like a clock or a PWM signal.
/// </summary>
/// <remarks>
/// The signal switches between 0 and the amplitude A with the period T. The pulse width τ is
/// measured between the 50 % points. The rise time t_r and the fall time t_f are measured over
/// the whole edge from 0 to 100 %. Datasheets and oscilloscopes give the rise time from 10 to 90 %
/// instead, which is 0.8 · t_r for a straight edge. <see cref="WholeEdgeSecondFromRiseTime"/> converts it.
/// With different edges, the faster one sets f₂, because it has more high-frequency content.
///
/// The amplitudes of the harmonics stay below an envelope with two corner frequencies:
/// up to f₁ = 1 / (π·τ) the envelope is flat at 2·A·τ / T, between f₁ and f₂ = 1 / (π·t_r)
/// it falls with 20 dB per decade, and above f₂ with 40 dB per decade.
///
/// A duty cycle D gives the same harmonics as 1 − D, because the inverted signal A − x(t) only
/// differs in the DC value. So τ in these formulas is the shorter of the pulse and the pause.
/// With the longer one, the envelope would still be above all harmonics, but too high. For a duty cycle D
/// near 100 %, it is 20·lg(1 / (π·(1 − D))) too high at the fundamental, for example 10 dB at 90 %.
///
/// All amplitudes are peak values of the sinusoidal harmonics. A spectrum analyzer shows
/// RMS values, which are lower by √2 (3.01 dB).
/// </remarks>
public sealed class TrapezoidSpectrum
{
    private TrapezoidSpectrum(double amplitudeVolt, double frequencyHz, double dutyCycle, double riseTimeSecond, double fallTimeSecond)
    {
        AmplitudeVolt = amplitudeVolt;
        FrequencyHz = frequencyHz;
        DutyCycle = dutyCycle;
        RiseTimeSecond = riseTimeSecond;
        FallTimeSecond = fallTimeSecond;
    }

    public double AmplitudeVolt { get; }

    /// <summary>
    /// The repetition frequency of the signal, which is also the frequency of the first harmonic.
    /// </summary>
    public double FrequencyHz { get; }

    /// <summary>
    /// The pulse width divided by the period, between 0 and 1.
    /// </summary>
    public double DutyCycle { get; }

    /// <summary>
    /// The whole rising edge from 0 to 100 %.
    /// </summary>
    public double RiseTimeSecond { get; }

    /// <summary>
    /// The whole falling edge from 100 to 0 %.
    /// </summary>
    public double FallTimeSecond { get; }

    /// <summary>
    /// The faster of the two edges, which sets f₂.
    /// </summary>
    public double FasterEdgeSecond => Math.Min(RiseTimeSecond, FallTimeSecond);

    public double PeriodSecond => 1 / FrequencyHz;

    public double PulseWidthSecond => DutyCycle * PeriodSecond;

    /// <summary>
    /// The shorter of the pulse and the pause, which is τ in the formulas.
    /// </summary>
    public double ShorterPartSecond => Math.Min(PulseWidthSecond, PeriodSecond - PulseWidthSecond);

    public bool IsPauseShorter => ShorterPartSecond < PulseWidthSecond;

    /// <summary>
    /// The corner frequency f₁ = 1 / (π·τ), where the envelope starts to fall with 20 dB per decade.
    /// </summary>
    public double FirstCornerFrequencyHz => 1 / (Math.PI * ShorterPartSecond);

    /// <summary>
    /// The corner frequency f₂ = 1 / (π·t_r) of the faster edge, where the envelope starts to fall with 40 dB per decade.
    /// </summary>
    public double SecondCornerFrequencyHz => 1 / (Math.PI * FasterEdgeSecond);

    /// <summary>
    /// The flat part of the envelope below f₁, which is 2·A·τ / T.
    /// </summary>
    public double LowFrequencyEnvelopeVolt => 2 * AmplitudeVolt * ShorterPartSecond / PeriodSecond;

    /// <summary>
    /// The part of a straight edge between 10 % and 90 % of the amplitude.
    /// </summary>
    public const double TenToNinetyPercentFraction = 0.8;

    /// <summary>
    /// Converts a 10–90 % rise time, as datasheets give it, into the whole edge from 0 to 100 %.
    /// </summary>
    public static double WholeEdgeSecondFromRiseTime(double riseTime10To90Second)
    {
        return riseTime10To90Second / TenToNinetyPercentFraction;
    }

    /// <summary>
    /// Converts the whole edge from 0 to 100 % into the 10–90 % rise time.
    /// </summary>
    public static double RiseTimeSecondFromWholeEdge(double wholeEdgeSecond)
    {
        return wholeEdgeSecond * TenToNinetyPercentFraction;
    }

    public static bool IsValidDutyCycle(double dutyCycle)
    {
        return double.IsFinite(dutyCycle) && dutyCycle > 0 && dutyCycle < 1;
    }

    /// <summary>
    /// The longest edge that fits, if both edges are equal. The pulse and the pause are measured at the
    /// 50 % points, so half of each edge lies inside them. Both edges together must fit into the pulse
    /// and into the pause: (t_r + t_f) / 2 ≤ min(τ, T − τ). Otherwise, the signal is no trapezoid anymore.
    /// </summary>
    public static double MaximumRiseTimeSecond(double frequencyHz, double dutyCycle)
    {
        double periodSecond = 1 / frequencyHz;
        double pulseWidthSecond = dutyCycle * periodSecond;
        double pauseSecond = periodSecond - pulseWidthSecond;

        return Math.Min(pulseWidthSecond, pauseSecond);
    }

    public static TrapezoidSpectrum Create(double amplitudeVolt, double frequencyHz, double dutyCycle, double riseTimeSecond)
    {
        return Create(amplitudeVolt, frequencyHz, dutyCycle, riseTimeSecond, riseTimeSecond);
    }

    public static TrapezoidSpectrum Create(double amplitudeVolt, double frequencyHz, double dutyCycle, double riseTimeSecond, double fallTimeSecond)
    {
        Guard.Positive(amplitudeVolt);
        Guard.Positive(frequencyHz);
        Guard.Positive(riseTimeSecond);
        Guard.Positive(fallTimeSecond);

        if (!IsValidDutyCycle(dutyCycle))
        {
            throw new ArgumentOutOfRangeException(nameof(dutyCycle), dutyCycle, "The duty cycle must be between 0 and 1.");
        }

        if ((riseTimeSecond + fallTimeSecond) / 2 > MaximumRiseTimeSecond(frequencyHz, dutyCycle))
        {
            throw new ArgumentOutOfRangeException(nameof(riseTimeSecond), riseTimeSecond, "The edges must fit into the pulse and into the pause.");
        }

        return new TrapezoidSpectrum(amplitudeVolt, frequencyHz, dutyCycle, riseTimeSecond, fallTimeSecond);
    }

    /// <summary>
    /// The upper limit of the harmonic amplitudes at a frequency, made of three straight lines
    /// in a log-log plot: flat, −20 dB per decade above f₁ and −40 dB per decade above f₂.
    /// </summary>
    public double EnvelopeVolt(double frequencyHz)
    {
        Guard.Positive(frequencyHz);

        double firstSlope = Math.Min(1, FirstCornerFrequencyHz / frequencyHz);
        double secondSlope = Math.Min(1, SecondCornerFrequencyHz / frequencyHz);

        return LowFrequencyEnvelopeVolt * firstSlope * secondSlope;
    }

    /// <summary>
    /// The exact amplitude of the n-th harmonic at n·f. With equal edges, it is
    /// cₙ = 2·A·τ/T · |sinc(n·π·τ/T)| · |sinc(n·π·t_r/T)|, with sinc(x) = sin(x) / x.
    /// </summary>
    /// <remarks>
    /// The two sinc terms are the reason for the corner frequencies. Each of them falls with 1/x
    /// at high frequencies, which gives the slopes of 20 and 40 dB per decade.
    /// At a duty cycle of 50 %, the first sinc term is zero for all even harmonics.
    ///
    /// The general form also holds for different edges. The derivative of the signal is a pulse of A / t_r
    /// on the rising edge and of −A / t_f on the falling edge, which lie τ apart. Its harmonics give
    /// cₙ = A / (n·π) · |s_r − s_f · e^(−j·2π·n·τ/T)|, with s_r = sinc(n·π·t_r/T) and s_f = sinc(n·π·t_f/T).
    /// For equal edges, this is the formula above.
    /// </remarks>
    public double HarmonicAmplitudeVolt(int harmonicNumber)
    {
        if (harmonicNumber < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(harmonicNumber), harmonicNumber, "The first harmonic has the number 1.");
        }

        double riseTerm = Sinc(harmonicNumber * Math.PI * RiseTimeSecond / PeriodSecond);
        double fallTerm = Sinc(harmonicNumber * Math.PI * FallTimeSecond / PeriodSecond);
        double phase = 2 * Math.PI * harmonicNumber * DutyCycle;

        // |s_r − s_f·e^(−jφ)|² = s_r² + s_f² − 2·s_r·s_f·cos φ
        double magnitudeSquared = riseTerm * riseTerm + fallTerm * fallTerm - 2 * riseTerm * fallTerm * Math.Cos(phase);

        return AmplitudeVolt / (harmonicNumber * Math.PI) * Math.Sqrt(Math.Max(0, magnitudeSquared));
    }

    /// <summary>
    /// Converts the peak amplitude of a harmonic into the RMS level in dBµV that a spectrum
    /// analyzer shows. For example, 1 V peak gives 116.99 dBµV.
    /// </summary>
    public static double ToAnalyzerLevelDbuV(double peakVolt)
    {
        const double MicrovoltPerVolt = 1e6;
        return Decibel.FromAmplitudeRatio(SineWave.RmsFromPeak(peakVolt) * MicrovoltPerVolt);
    }

    private static double Sinc(double x)
    {
        return Math.Sin(x) / x;
    }
}
