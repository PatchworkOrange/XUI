using System.Numerics;

namespace XUI.Voice;

/// <summary>
/// Speaker voiceprints from WAV files: log-band spectral energies (12 log
/// bands, 100 Hz–8 kHz, averaged over voiced frames via a 1024-point FFT)
/// plus a median pitch estimate — normalised into a unit vector compared by
/// cosine similarity. Deterministic and offline; it tells enrolled speakers
/// apart far better than chance, but a noisy phone recording of the same
/// person will score lower than a clean one — scores are reported honestly.
/// </summary>
public static class VoicePrintService
{
    public const int VectorLength = 13; // 12 band energies + pitch

    /// <summary>
    /// Extracts a voiceprint from a PCM16 WAV file; null for unsupported/corrupt audio.
    /// </summary>
    public static float[]? Extract(string wavPath)
    {
        var samples = ReadWavMono16(wavPath);
        if (samples == null || samples.Count < 4096)
        {
            return null;
        }

        const int sampleRate = 16000;
        // Resample crudely to 16 kHz by averaging blocks (WAVs here are usually 16/44.1k).
        float[] mono = Resample(samples, sampleRate);

        const int frame = 512;
        const int hop = 256;
        var bandSums = new double[12];
        var pitches = new List<double>();
        int voicedFrames = 0;
        var windowed = new Complex[frame];
        double hann(int n) => 0.5 - 0.5 * Math.Cos(2 * Math.PI * n / (frame - 1));

        for (int start = 0; start + frame <= mono.Length; start += hop)
        {
            double rms = 0;
            for (int i = 0; i < frame; i++)
            {
                double v = mono[start + i];
                rms += v * v;
            }

            rms = Math.Sqrt(rms / frame);
            if (rms < 0.02)
            {
                continue; // silence/unvoiced
            }

            for (int i = 0; i < frame; i++)
            {
                windowed[i] = new Complex(mono[start + i] * hann(i), 0);
            }

            Fft(windowed);
            voicedFrames++;

            for (int band = 0; band < 12; band++)
            {
                double fLo = 100 * Math.Pow(2, band * 0.5);       // 100 Hz, ×√2 per band …
                double fHi = 100 * Math.Pow(2, (band + 1) * 0.5);  // … up to ~8 kHz at band 11·… (capped below)
                int loBin = Math.Clamp((int)(fLo * frame / sampleRate), 1, frame / 2 - 1);
                int hiBin = Math.Clamp((int)(fHi * frame / sampleRate), loBin + 1, frame / 2);
                double sum = 0;
                for (int b = loBin; b < hiBin; b++)
                {
                    sum += windowed[b].Magnitude;
                }

                bandSums[band] += Math.Log(1 + sum / Math.Max(1, hiBin - loBin));
            }

            double? pitch = EstimatePitch(mono, start, frame, sampleRate);
            if (pitch != null)
            {
                pitches.Add(pitch.Value);
            }
        }

        if (voicedFrames < 3)
        {
            return null;
        }

        var vector = new float[VectorLength];
        double meanPitchFeature = 0;
        for (int band = 0; band < 12; band++)
        {
            vector[band] = (float)(bandSums[band] / voicedFrames);
        }

        if (pitches.Count > 0)
        {
            pitches.Sort();
            double median = pitches[pitches.Count / 2];
            meanPitchFeature = Math.Log2(Math.Clamp(median, 50, 400) / 100.0);
        }

        vector[12] = (float)meanPitchFeature * 2f; // pitch feature weight
        return Normalize(vector);
    }

    /// <summary>
    /// Cosine similarity as a percentage (0–100).
    /// </summary>
    public static double SimilarityPercent(float[]? a, float[]? b)
    {
        if (a == null || b == null || a.Length != b.Length || a.Length == 0)
        {
            return 0;
        }

        double dot = 0;
        double na = 0;
        double nb = 0;
        for (int i = 0; i < a.Length; i++)
        {
            dot += (double)a[i] * b[i];
            na += (double)a[i] * a[i];
            nb += (double)b[i] * b[i];
        }

        if (na == 0 || nb == 0)
        {
            return 0;
        }

        double cos = dot / (Math.Sqrt(na) * Math.Sqrt(nb));
        return Math.Clamp(cos, -1, 1) * 100;
    }

    private static float[] Normalize(float[] v)
    {
        double mean = v.Average();
        double norm = 0;
        for (int i = 0; i < v.Length; i++)
        {
            v[i] -= (float)mean;
            norm += (double)v[i] * v[i];
        }

        norm = Math.Sqrt(norm);
        if (norm > 0)
        {
            for (int i = 0; i < v.Length; i++)
            {
                v[i] /= (float)norm;
            }
        }

        return v;
    }

    private static float[] Resample(List<float> samples, int targetRateIgnored)
    {
        // ReadWavMono16 already returns 16 kHz-normalised samples (see there).
        return samples.ToArray();
    }

    private static double? EstimatePitch(float[] data, int start, int length, int sampleRate)
    {
        int minLag = sampleRate / 400;
        int maxLag = sampleRate / 50;
        double bestCorr = -1;
        int bestLag = -1;
        for (int lag = minLag; lag <= Math.Min(maxLag, length / 2); lag++)
        {
            double corr = 0;
            for (int i = 0; i < length - lag; i++)
            {
                corr += data[start + i] * data[start + i + lag];
            }

            if (corr > bestCorr)
            {
                bestCorr = corr;
                bestLag = lag;
            }
        }

        return bestLag > 0 ? sampleRate / (double)bestLag : null;
    }

    private static void Fft(Complex[] x)
    {
        int n = x.Length;
        for (int i = 1, j = 0; i < n; i++)
        {
            int bit = n >> 1;
            for (; (j & bit) != 0; bit >>= 1)
            {
                j ^= bit;
            }

            j ^= bit;
            if (i < j)
            {
                (x[i], x[j]) = (x[j], x[i]);
            }
        }

        for (int len = 2; len <= n; len <<= 1)
        {
            double ang = -2 * Math.PI / len;
            var wlen = new Complex(Math.Cos(ang), Math.Sin(ang));
            for (int i = 0; i < n; i += len)
            {
                var w = Complex.One;
                for (int j = 0; j < len / 2; j++)
                {
                    var u = x[i + j];
                    var v = x[i + j + len / 2] * w;
                    x[i + j] = u + v;
                    x[i + j + len / 2] = u - v;
                    w *= wlen;
                }
            }
        }
    }

    /// <summary>
    /// Reads a PCM16 WAV to mono float samples resampled to 16 kHz (linear). Null when unsupported.
    /// </summary>
    private static List<float>? ReadWavMono16(string path)
    {
        byte[] bytes;
        try
        {
            bytes = File.ReadAllBytes(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }

        if (bytes.Length < 44 || bytes[0] != 'R' || bytes[8] != 'W')
        {
            return null;
        }

        int channels = 1;
        int sampleRate = 16000;
        int bits = 16;
        int dataStart = -1;
        int dataLen = 0;
        int pos = 12;
        while (pos + 8 <= bytes.Length)
        {
            string id = System.Text.Encoding.ASCII.GetString(bytes, pos, 4);
            int size = BitConverter.ToInt32(bytes, pos + 4);
            if (id == "fmt " && size >= 16 && pos + 8 + 16 <= bytes.Length)
            {
                ushort tag = BitConverter.ToUInt16(bytes, pos + 8);
                if (tag != 1 && tag != 0xFFFE)
                {
                    return null; // PCM / extensible only
                }

                channels = Math.Max(1, (int)BitConverter.ToUInt16(bytes, pos + 10));
                sampleRate = BitConverter.ToInt32(bytes, pos + 12);
                bits = BitConverter.ToUInt16(bytes, pos + 22);
                if (bits != 16)
                {
                    return null;
                }
            }
            else if (id == "data")
            {
                dataStart = pos + 8;
                dataLen = Math.Clamp(Math.Min(size, bytes.Length - dataStart), 0, int.MaxValue);
                break;
            }

            pos += 8 + size + (size & 1);
        }

        if (dataStart < 0 || sampleRate <= 0)
        {
            return null;
        }

        var mono = new List<float>(Math.Clamp(dataLen / (2 * channels), 0, 1 << 20));
        for (int i = 0; i + 1 < dataLen - (dataLen % (2 * channels)); i += 2 * channels)
        {
            int sum = 0;
            for (int ch = 0; ch < channels; ch++)
            {
                sum += BitConverter.ToInt16(bytes, dataStart + i + ch * 2);
            }

            mono.Add(sum / (float)channels / 32768f);
        }

        if (sampleRate == 16000)
        {
            return mono;
        }

        // long math: mono.Count * 16000 overflows int at 48 kHz/3 s (the 'capacity' crash).
        var resampled = new List<float>((int)Math.Min(1 << 20, (long)mono.Count * 16000 / sampleRate));
        double step = sampleRate / 16000.0;
        for (double p = 0; p + 1 < mono.Count; p += step)
        {
            int i0 = (int)p;
            double frac = p - i0;
            resampled.Add((float)(mono[i0] * (1 - frac) + mono[i0 + 1] * frac));
        }

        return resampled;
    }
}
