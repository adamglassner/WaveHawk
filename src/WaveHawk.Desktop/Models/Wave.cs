namespace WaveHawk.Models;

/// <summary>
/// Made-up but convincing audio for the sample sessions: a loudness (0 to 1) at any moment of a clip, worked out from
/// the clip's style, seed and tempo. Nothing is decoded yet, so the waveform and spectral pictures are drawn from this.
/// The same time always gives the same value, so zooming in and out keeps the shape.
/// </summary>
public static class Wave
{
    /// <summary>Repeatable noise in 0..1 for an integer position.</summary>
    public static double Noise(int seed, long i)
    {
        unchecked
        {
            ulong x = ((ulong)i * 0x9E3779B97F4A7C15UL) ^ ((ulong)(long)seed * 0x632BE59BD9B4E019UL);
            x ^= x >> 30; x *= 0xBF58476D1CE4E5B9UL;
            x ^= x >> 27; x *= 0x94D049BB133111EBUL;
            x ^= x >> 31;
            return (x >> 11) * (1.0 / (1UL << 53));
        }
    }

    /// <summary>Smoothly interpolated noise; <paramref name="rate"/> is changes per second.</summary>
    public static double Smooth(int seed, double t, double rate)
    {
        double p = t * rate;
        long i = (long)Math.Floor(p);
        double f = p - i;
        f = f * f * (3 - 2 * f);
        return Noise(seed, i) * (1 - f) + Noise(seed, i + 1) * f;
    }

    /// <summary>Loudness 0..1 at <paramref name="t"/> seconds into a clip <paramref name="length"/> seconds long.</summary>
    public static double Amp(WaveStyle style, int seed, double t, double length, double bpm)
    {
        if (t < 0 || t > length) return 0;
        double beat = 60.0 / Math.Max(40, bpm);
        double grain = 0.10 + 0.9 * Noise(seed + 7, (long)(t * 180)); // fine detail, visible when zoomed in
        double a;
        switch (style)
        {
            case WaveStyle.Drums:
            {
                double eighth = beat / 2;
                double ph = (t % eighth) / eighth;
                int step = (int)(t / eighth);
                bool kick = step % 2 == 0;
                bool snare = step % 4 == 2;
                double hit = Math.Exp(-ph * (kick ? 7 : 11)) * (kick ? 1.0 : snare ? 0.85 : 0.45);
                a = 0.10 + 0.85 * hit * (0.8 + 0.2 * grain);
                break;
            }
            case WaveStyle.Bass:
            {
                double ph = (t % beat) / beat;
                a = 0.42 + 0.32 * Math.Exp(-ph * 3.5) + 0.08 * Smooth(seed, t, 3) + 0.06 * grain;
                break;
            }
            case WaveStyle.Synth:
            {
                double sixteenth = beat / 4;
                double ph = (t % sixteenth) / sixteenth;
                bool rest = Noise(seed, (long)(t / sixteenth)) < 0.22;
                a = rest ? 0.08 * grain : 0.35 + 0.35 * Math.Exp(-ph * 2.5) + 0.1 * grain;
                break;
            }
            case WaveStyle.Pad:
                a = 0.38 + 0.18 * Math.Sin(t * 0.9 + seed) + 0.12 * Smooth(seed, t, 0.7) + 0.05 * grain;
                break;
            case WaveStyle.Vocal:
            case WaveStyle.Speech:
            {
                bool speech = style == WaveStyle.Speech;
                // Phrases separated by breaths
                double phraseLen = speech ? 3.2 : 4.4;
                long phrase = (long)(t / phraseLen);
                double inPhrase = t - phrase * phraseLen;
                double gap = (speech ? 0.35 : 0.6) + 0.5 * Noise(seed + 3, phrase);
                if (inPhrase > phraseLen - gap) { a = 0.02 + 0.03 * grain; break; }
                double syl = speech ? 7.5 : 3.2; // syllables per second
                double s = Math.Abs(Math.Sin(t * Math.PI * syl + Noise(seed, phrase) * 3));
                double phraseLevel = 0.55 + 0.4 * Noise(seed + 1, phrase);
                a = phraseLevel * (0.30 + 0.70 * s) * (0.75 + 0.25 * grain);
                break;
            }
            case WaveStyle.Guitar:
            {
                double strum = beat * 2;
                double ph = (t % strum) / strum;
                a = 0.12 + 0.72 * Math.Exp(-ph * 2.2) * (0.85 + 0.15 * Noise(seed, (long)(t / strum))) + 0.08 * grain;
                break;
            }
            case WaveStyle.Music:
            {
                double ph = (t % beat) / beat;
                a = 0.45 + 0.22 * Math.Exp(-ph * 5) + 0.12 * Smooth(seed, t, 0.5) + 0.08 * grain;
                break;
            }
            case WaveStyle.Ambience:
                a = 0.14 + 0.10 * Smooth(seed, t, 0.4) + 0.06 * Smooth(seed + 9, t, 4) + 0.05 * grain
                    + (Noise(seed + 5, (long)(t * 2)) > 0.93 ? 0.25 * Math.Exp(-((t * 2) % 1) * 6) : 0); // the odd bird or splash
                break;
            case WaveStyle.Riser:
                a = 0.05 + 0.9 * Math.Pow(t / length, 2.2) * (0.85 + 0.15 * grain);
                break;
            case WaveStyle.Impact:
                a = 0.04 + 0.95 * Math.Exp(-t * 2.6) * (0.85 + 0.15 * grain);
                break;
            default:
                a = 0.5;
                break;
        }
        // Short fades at the clip edges so nothing clicks.
        double edge = Math.Min(0.02, length / 10);
        if (t < edge) a *= t / edge;
        if (length - t < edge) a *= (length - t) / edge;
        return Math.Clamp(a, 0, 1);
    }

    /// <summary>A rough brightness 0..1 for a frequency band (0 = lowest, 1 = highest) at time t, for the spectral view.</summary>
    public static double Spectrum(WaveStyle style, int seed, double t, double length, double bpm, double band)
    {
        double amp = Amp(style, seed, t, length, bpm);
        if (amp <= 0) return 0;
        // Where the energy sits for each kind of sound
        (double centre, double width, double harmonics) = style switch
        {
            WaveStyle.Drums => (0.15, 0.9, 0.0),
            WaveStyle.Bass => (0.06, 0.12, 0.5),
            WaveStyle.Synth => (0.35, 0.35, 1.0),
            WaveStyle.Pad => (0.30, 0.40, 0.8),
            WaveStyle.Vocal => (0.28, 0.30, 1.0),
            WaveStyle.Speech => (0.22, 0.28, 0.9),
            WaveStyle.Guitar => (0.25, 0.35, 1.0),
            WaveStyle.Music => (0.25, 0.60, 0.5),
            WaveStyle.Ambience => (0.55, 0.80, 0.0),
            WaveStyle.Riser => (0.30 + 0.5 * t / Math.Max(0.1, length), 0.25, 0.3),
            _ => (0.10, 0.70, 0.0),
        };
        double d = (band - centre) / width;
        double body = Math.Exp(-d * d * 2);
        double stripes = harmonics > 0 ? 0.5 + 0.5 * Math.Cos(band * 70 + Smooth(seed, t, 2) * 6) : 1;
        double hiss = 0.15 * Noise(seed + 11, (long)(band * 400) + (long)(t * 60) * 1000);
        return Math.Clamp(amp * (body * (1 - harmonics * 0.55 + harmonics * 0.55 * stripes) + hiss), 0, 1);
    }
}
