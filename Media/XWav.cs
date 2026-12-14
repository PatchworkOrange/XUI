using System.Buffers.Binary;
using System.Text;

namespace XUI.Media;

/// <summary>
/// A dependency-free WAV (RIFF/PCM) reader and writer, plus helpers to flatten samples to mono float for waveform
/// drawing or FFT. Supports 8/16/24/32-bit integer and 32-bit float PCM. Pure and unit-testable.
/// </summary>
public static class XWav
{
    /// <summary>
    /// Read a WAV file's format and raw PCM bytes.
    /// </summary>
    public static (XWavFormat Format, byte[] Pcm) Read(byte[] file)
    {
        ArgumentNullException.ThrowIfNull(file);
        var d = file.AsSpan();
        if (d.Length < 12 || !Ascii(d, "RIFF") || !Ascii(d[8..], "WAVE"))
        {
            throw new FormatException("Not a RIFF/WAVE file.");
        }

        int i = 12;
        XWavFormat? fmt = null;
        byte[]? pcm = null;
        while (i + 8 <= d.Length)
        {
            string id = Encoding.ASCII.GetString(d.Slice(i, 4));
            int size = BinaryPrimitives.ReadInt32LittleEndian(d.Slice(i + 4, 4));
            int body = i + 8;
            if (id == "fmt ")
            {
                int audioFormat = BinaryPrimitives.ReadUInt16LittleEndian(d.Slice(body, 2));
                int channels = BinaryPrimitives.ReadUInt16LittleEndian(d.Slice(body + 2, 2));
                int rate = BinaryPrimitives.ReadInt32LittleEndian(d.Slice(body + 4, 4));
                int bits = BinaryPrimitives.ReadUInt16LittleEndian(d.Slice(body + 14, 2));
                fmt = new XWavFormat(rate, channels, bits, audioFormat == 3);
            }
            else if (id == "data")
            {
                int len = Math.Min(size, d.Length - body);
                pcm = d.Slice(body, len).ToArray();
            }

            i = body + size + (size & 1); // chunks are word-aligned
        }

        if (fmt is null || pcm is null)
        {
            throw new FormatException("WAV is missing fmt or data chunk.");
        }

        return (fmt, pcm);
    }

    public static (XWavFormat Format, byte[] Pcm) ReadFile(string path) => Read(File.ReadAllBytes(path));

    /// <summary>
    /// Build a complete WAV file (header + PCM) from a format and raw PCM bytes.
    /// </summary>
    public static byte[] Write(XWavFormat fmt, byte[] pcm)
    {
        ArgumentNullException.ThrowIfNull(fmt);
        ArgumentNullException.ThrowIfNull(pcm);
        using var ms = new MemoryStream(44 + pcm.Length);
        using var w = new BinaryWriter(ms, Encoding.ASCII, leaveOpen: true);
        w.Write("RIFF"u8.ToArray());
        w.Write(36 + pcm.Length);
        w.Write("WAVE"u8.ToArray());
        w.Write("fmt "u8.ToArray());
        w.Write(16);
        w.Write((short)(fmt.IsFloat ? 3 : 1));
        w.Write((short)fmt.Channels);
        w.Write(fmt.SampleRate);
        w.Write(fmt.ByteRate);
        w.Write((short)fmt.BlockAlign);
        w.Write((short)fmt.BitsPerSample);
        w.Write("data"u8.ToArray());
        w.Write(pcm.Length);
        w.Flush();
        ms.Write(pcm, 0, pcm.Length);
        return ms.ToArray();
    }

    public static void WriteFile(string path, XWavFormat fmt, byte[] pcm) => File.WriteAllBytes(path, Write(fmt, pcm));

    /// <summary>
    /// Duration in seconds for a given PCM byte count.
    /// </summary>
    public static double DurationSeconds(XWavFormat fmt, long pcmBytes) => fmt.ByteRate <= 0 ? 0 : (double)pcmBytes / fmt.ByteRate;

    /// <summary>
    /// Flatten PCM to a mono float array in [-1, 1], averaging channels.
    /// </summary>
    public static float[] ToMonoFloat(XWavFormat fmt, byte[] pcm)
    {
        int bytesPerSample = fmt.BitsPerSample / 8;
        if (bytesPerSample == 0 || fmt.Channels == 0)
        {
            return [];
        }

        int frames = pcm.Length / (bytesPerSample * fmt.Channels);
        var mono = new float[frames];
        var d = pcm.AsSpan();
        for (int f = 0; f < frames; f++)
        {
            double sum = 0;
            for (int c = 0; c < fmt.Channels; c++)
            {
                int off = (f * fmt.Channels + c) * bytesPerSample;
                sum += SampleAt(d, off, fmt);
            }

            mono[f] = (float)(sum / fmt.Channels);
        }

        return mono;
    }

    private static double SampleAt(ReadOnlySpan<byte> d, int off, XWavFormat fmt)
    {
        switch (fmt.BitsPerSample)
        {
            case 8:
                return (d[off] - 128) / 128.0;                                   // unsigned
            case 16:
                return BinaryPrimitives.ReadInt16LittleEndian(d.Slice(off, 2)) / 32768.0;
            case 24:
                int v24 = d[off] | d[off + 1] << 8 | (sbyte)d[off + 2] << 16;        // sign-extend
                return v24 / 8388608.0;
            case 32:
                if (fmt.IsFloat)
                {
                    return BitConverter.ToSingle(d.Slice(off, 4));
                }

                return BinaryPrimitives.ReadInt32LittleEndian(d.Slice(off, 4)) / 2147483648.0;
            default:
                return 0;
        }
    }

    private static bool Ascii(ReadOnlySpan<byte> d, string s)
    {
        if (d.Length < s.Length)
        {
            return false;
        }

        for (int i = 0; i < s.Length; i++)
        {
            if (d[i] != (byte)s[i])
            {
                return false;
            }
        }

        return true;
    }
}
