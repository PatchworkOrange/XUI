namespace XUI.PE;

/// <summary>
/// Shannon entropy helpers (0 = constant bytes, 8 = uniform random).
/// High entropy in executable code often means packing/encryption.
/// </summary>
public static class PeEntropy
{
    public static double Compute(ReadOnlySpan<byte> data)
    {
        if (data.Length == 0)
        {
            return 0;
        }

        Span<int> counts = stackalloc int[256];
        foreach (byte b in data)
        {
            counts[b]++;
        }

        double entropy = 0;
        double length = data.Length;
        foreach (int count in counts)
        {
            if (count == 0)
            {
                continue;
            }

            double p = count / length;
            entropy -= p * Math.Log2(p);
        }

        return entropy;
    }

    /// <summary>
    /// Sliding-window entropy over raw bytes, downsampled to at most
    /// <paramref name="maxPoints"/> points for graphing.
    /// </summary>
    public static List<EntropyPoint> Sliding(byte[] bytes, int window = 512, int maxPoints = 4096)
    {
        var points = new List<EntropyPoint>();
        if (bytes.Length == 0)
        {
            return points;
        }

        int step = Math.Max(1, (int)Math.Ceiling(bytes.Length / (double)Math.Max(1, maxPoints)));
        for (long offset = 0; offset < bytes.Length; offset += step)
        {
            int start = (int)offset;
            int length = (int)Math.Min(window, bytes.Length - start);
            points.Add(new EntropyPoint(offset, Compute(bytes.AsSpan(start, length))));
        }

        return points;
    }
}
