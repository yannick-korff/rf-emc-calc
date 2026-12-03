using RfCalc.Core;

namespace RfCalc.Core.Tests;

public class TrapezoidSpectrumTests
{
    /// <summary>
    /// A 5 V clock with 10 MHz, 50 % duty cycle and 1 ns rise time, a common textbook example.
    /// </summary>
    private static TrapezoidSpectrum Clock() => TrapezoidSpectrum.Create(5, 10e6, 0.5, 1e-9);

    [Fact]
    public void TheCornerFrequenciesFollowFromPulseWidthAndRiseTime()
    {
        var spectrum = Clock();

        // f₁ = 1 / (π · 50 ns), f₂ = 1 / (π · 1 ns)
        Assert.Equal(6.3662e6, spectrum.FirstCornerFrequencyHz, 1e2);
        Assert.Equal(318.31e6, spectrum.SecondCornerFrequencyHz, 1e4);
        Assert.Equal(5, spectrum.LowFrequencyEnvelopeVolt, 1e-12);
    }

    [Fact]
    public void ATenToNinetyPercentRiseTimeIsEightyPercentOfTheWholeEdge()
    {
        // A straight edge of 1 ns passes 10 % after 0.1 ns and 90 % after 0.9 ns, so 0.8 ns apart.
        Assert.Equal(1e-9, TrapezoidSpectrum.WholeEdgeSecondFromRiseTime(0.8e-9), 1e-21);
        Assert.Equal(0.8e-9, TrapezoidSpectrum.RiseTimeSecondFromWholeEdge(1e-9), 1e-21);
    }

    [Fact]
    public void TheEnvelopeFallsWith20DecibelPerDecadeBetweenTheCorners()
    {
        var spectrum = Clock();

        double atTenTimesF1 = spectrum.EnvelopeVolt(10 * spectrum.FirstCornerFrequencyHz);

        Assert.Equal(spectrum.LowFrequencyEnvelopeVolt / 10, atTenTimesF1, 1e-12);
    }

    [Fact]
    public void TheEnvelopeFallsWith40DecibelPerDecadeAboveTheSecondCorner()
    {
        var spectrum = Clock();

        double atF2 = spectrum.EnvelopeVolt(spectrum.SecondCornerFrequencyHz);
        double atTenTimesF2 = spectrum.EnvelopeVolt(10 * spectrum.SecondCornerFrequencyHz);

        Assert.Equal(-40, Decibel.FromAmplitudeRatio(atTenTimesF2 / atF2), 1e-9);
    }

    [Fact]
    public void AFastSquareWaveHasTheKnownFundamentalOf2AOverPi()
    {
        var spectrum = TrapezoidSpectrum.Create(1, 1e6, 0.5, 1e-15);

        Assert.Equal(2 / Math.PI, spectrum.HarmonicAmplitudeVolt(1), 1e-9);
        Assert.Equal(2 / (3 * Math.PI), spectrum.HarmonicAmplitudeVolt(3), 1e-9);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(4)]
    [InlineData(100)]
    public void AtFiftyPercentDutyCycleTheEvenHarmonicsAreZero(int harmonicNumber)
    {
        Assert.Equal(0, Clock().HarmonicAmplitudeVolt(harmonicNumber), 1e-12);
    }

    [Theory]
    [InlineData(0.5)]
    [InlineData(0.1)]
    [InlineData(0.73)]
    public void NoHarmonicIsAboveTheEnvelope(double dutyCycle)
    {
        var spectrum = TrapezoidSpectrum.Create(3.3, 1e6, dutyCycle, 5e-9);

        for (int harmonicNumber = 1; harmonicNumber <= 2000; harmonicNumber++)
        {
            double harmonic = spectrum.HarmonicAmplitudeVolt(harmonicNumber);
            double envelope = spectrum.EnvelopeVolt(harmonicNumber * spectrum.FrequencyHz);

            Assert.True(harmonic <= envelope * (1 + 1e-12), $"Harmonic {harmonicNumber} is above the envelope.");
        }
    }

    [Theory]
    [InlineData(0.1, 1)]
    [InlineData(0.1, 3)]
    [InlineData(0.3, 7)]
    [InlineData(0.42, 25)]
    public void ADutyCycleAndItsInverseGiveTheSameHarmonics(double dutyCycle, int harmonicNumber)
    {
        var pulse = TrapezoidSpectrum.Create(5, 1e6, dutyCycle, 5e-9);
        var inverse = TrapezoidSpectrum.Create(5, 1e6, 1 - dutyCycle, 5e-9);

        Assert.Equal(pulse.HarmonicAmplitudeVolt(harmonicNumber), inverse.HarmonicAmplitudeVolt(harmonicNumber), 1e-12);
        Assert.Equal(pulse.EnvelopeVolt(harmonicNumber * 1e6), inverse.EnvelopeVolt(harmonicNumber * 1e6), 1e-12);
    }

    [Fact]
    public void TheEnvelopeOfALongPulseFollowsTheShortPause()
    {
        // 90 % duty cycle with a fast edge: the fundamental is 2A·sin(0.9π)/π = 0.197·A.
        // With the pulse instead of the pause, the envelope would be 2A·0.9 = 1.8·A, 19 dB too high.
        var spectrum = TrapezoidSpectrum.Create(1, 1e6, 0.9, 1e-12);

        Assert.True(spectrum.IsPauseShorter);
        Assert.Equal(100e-9, spectrum.ShorterPartSecond, 1e-15);
        Assert.Equal(0.2, spectrum.LowFrequencyEnvelopeVolt, 1e-12);
        Assert.Equal(2 * Math.Sin(0.9 * Math.PI) / Math.PI, spectrum.HarmonicAmplitudeVolt(1), 1e-9);
        Assert.True(spectrum.EnvelopeVolt(1e6) < 1.02 * spectrum.HarmonicAmplitudeVolt(1));
    }

    [Fact]
    public void ATriangleHasTheKnownHarmonics()
    {
        // 50 % duty cycle with the edge as long as the pulse: cₙ = 4A / (π²·n²) for odd n.
        var triangle = TrapezoidSpectrum.Create(1, 1e6, 0.5, 500e-9);

        Assert.Equal(4 / (Math.PI * Math.PI), triangle.HarmonicAmplitudeVolt(1), 1e-12);
        Assert.Equal(4 / (Math.PI * Math.PI * 9), triangle.HarmonicAmplitudeVolt(3), 1e-12);
    }

    [Theory]
    [InlineData(0.5, 60e-9)]  // longer than the pulse of 50 ns
    [InlineData(0.9, 20e-9)]  // longer than the pause of 10 ns
    [InlineData(0, 1e-9)]
    [InlineData(1, 1e-9)]
    public void InvalidTimingsAreRejected(double dutyCycle, double riseTimeSecond)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => TrapezoidSpectrum.Create(5, 10e6, dutyCycle, riseTimeSecond));
    }

    [Fact]
    public void OneVoltPeakIsAbout117DecibelMicrovoltOnTheAnalyzer()
    {
        Assert.Equal(116.9897, TrapezoidSpectrum.ToAnalyzerLevelDbuV(1), 1e-4);
    }

    [Fact]
    public void TheFirstHarmonicHasTheNumberOne()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Clock().HarmonicAmplitudeVolt(0));
    }
}
