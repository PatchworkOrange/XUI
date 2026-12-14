namespace XUI.Media;

/// <summary>
/// A compact radix-2 FFT with windowing and a magnitude-spectrum helper, for audio spectrum/visualiser work.
/// Pure maths — unit-testable (an FFT of a pure sine peaks at its frequency bin).
/// </summary>
public static class XFft
{
    /// <summary>
    /// In-place iterative Cooley-Tukey FFT. Lengths must be a power of two.
    /// </summary>
    public static void Forward(double[] re, double[] im)
    {
        ArgumentNullException.ThrowIfNull(re);
        ArgumentNullException.ThrowIfNull(im);
        int n = re.Length;
        if (n != im.Length)
        {
            throw new ArgumentException("re and im must be the same length.");
        }

        if (n == 0 || (n & (n - 1)) != 0)
        {
            throw new ArgumentException("Length must be a power of two.");
        }

        // bit-reversal permutation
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
                (re[i], re[j]) = (re[j], re[i]);
                (im[i], im[j]) = (im[j], im[i]);
            }
        }

        for (int len = 2; len <= n; len <<= 1)
        {
            double ang = -2 * Math.PI / len;
            double wReal = Math.Cos(ang);
            double wImag = Math.Sin(ang);
            for (int i = 0; i < n; i += len)
            {
                double curReal = 1;
                double curImag = 0;
                for (int k = 0; k < len / 2; k++)
                {
                    int a = i + k;
                    int b = i + k + len / 2;
                    double tReal = re[b] * curReal - im[b] * curImag;
                    double tImag = re[b] * curImag + im[b] * curReal;
                    re[b] = re[a] - tReal;
                    im[b] = im[a] - tImag;
                    re[a] += tReal;
                    im[a] += tImag;
                    double nextReal = curReal * wReal - curImag * wImag;
                    curImag = curReal * wImag + curImag * wReal;
                    curReal = nextReal;
                }
            }
        }
    }

    /// <summary>
    /// A Hann window of length <paramref name="n"/>.
    /// </summary>
    public static double[] Hann(int n)
    {
        var w = new double[n];
        for (int i = 0; i < n; i++)
        {
            w[i] = 0.5 * (1 - Math.Cos(2 * Math.PI * i / (n - 1)));
        }

        return w;
    }

    /// <summary>
    /// Compute a magnitude spectrum from real samples: pads to a power of two, applies a Hann window and returns the
    /// first half of the magnitudes (bin i ↔ frequency i·sampleRate/N).
    /// </summary>
    public static double[] Magnitude(ReadOnlySpan<double> samples, bool window = true)
    {
        int n = NextPow2(samples.Length);
        if (n < 2)
        {
            return [];
        }

        var re = new double[n];
        var im = new double[n];
        double[]? w = window ? Hann(n) : null;
        for (int i = 0; i < samples.Length; i++)
        {
            re[i] = window ? samples[i] * w![i] : samples[i];
        }

        Forward(re, im);
        int half = n / 2;
        var mag = new double[half];
        for (int i = 0; i < half; i++)
        {
            mag[i] = Math.Sqrt(re[i] * re[i] + im[i] * im[i]);
        }

        return mag;
    }

    /// <summary>
    /// Convert a magnitude to decibels (20·log10), floored.
    /// </summary>
    public static double ToDecibels(double magnitude, double floorDb = -120) =>
        magnitude <= 0 ? floorDb : Math.Max(floorDb, 20 * Math.Log10(magnitude));

    /// <summary>
    /// The next power of two ≥ <paramref name="v"/>.
    /// </summary>
    public static int NextPow2(int v)
    {
        if (v <= 1)
        {
            return 1;
        }

        int p = 1;
        while (p < v)
        {
            p <<= 1;
        }

        return p;
    }
}
