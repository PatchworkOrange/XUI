using System.Runtime.InteropServices;

namespace XUI.Icons;

/// <summary>
/// Asks GDI which characters a font really contains (no font-linking fallback).
/// </summary>
public static partial class FontCoverage
{
    private static readonly Dictionary<string, (int First, int Last)[]> RangeCache = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// The Unicode ranges (BMP) the font covers, merged and sorted.
    /// </summary>
    public static IReadOnlyList<(int First, int Last)> GetRanges(string fontName)
    {
        if (RangeCache.TryGetValue(fontName, out var cached))
        {
            return cached;
        }

        var result = new List<(int, int)>();
        WithFont(fontName, hdc =>
        {
            uint size = GetFontUnicodeRanges(hdc, IntPtr.Zero);
            if (size == 0)
            {
                return;
            }

            var buf = Marshal.AllocHGlobal((int)size);
            try
            {
                GetFontUnicodeRanges(hdc, buf);
                // GLYPHSET: cbThis, flAccel, cGlyphsSupported, cRanges, then WCRANGE { WCHAR wcLow; USHORT cGlyphs; }[]
                int ranges = Marshal.ReadInt32(buf, 12);
                for (int i = 0; i < ranges; i++)
                {
                    int low = (ushort)Marshal.ReadInt16(buf, 16 + i * 4);
                    int count = (ushort)Marshal.ReadInt16(buf, 18 + i * 4);
                    if (count > 0)
                    {
                        result.Add((low, low + count - 1));
                    }
                }
            }
            finally
            {
                Marshal.FreeHGlobal(buf);
            }
        });
        result.Sort();
        var merged = new List<(int First, int Last)>();
        foreach (var r in result)
        {
            if (merged.Count > 0 && r.Item1 <= merged[^1].Last + 1)
            {
                merged[^1] = (merged[^1].First, Math.Max(merged[^1].Last, r.Item2));
            }
            else
            {
                merged.Add(r);
            }
        }

        var arr = merged.ToArray();
        RangeCache[fontName] = arr;
        return arr;
    }

    /// <summary>
    /// Every BMP code point the font covers, in order.
    /// </summary>
    public static IEnumerable<int> GetCodePoints(string fontName)
    {
        foreach (var (first, last) in GetRanges(fontName))
        {
            for (int c = first; c <= last; c++)
            {
                if (c is < 0xD800 or > 0xDFFF)
                {
                    yield return c;
                }
            }
        }
    }

    /// <summary>
    /// Number of BMP characters the font covers.
    /// </summary>
    public static int CountCodePoints(string fontName) => GetRanges(fontName).Sum(r => r.Last - r.First + 1);

    /// <summary>
    /// True when the font has a real glyph for the (BMP) code point.
    /// </summary>
    public static bool HasGlyph(string fontName, int code)
    {
        if (code > 0xFFFF)
        {
            return false;
        }

        foreach (var (first, last) in GetRanges(fontName))
        {
            if (code < first)
            {
                return false;
            }

            if (code <= last)
            {
                return true;
            }
        }

        return false;
    }

    private static void WithFont(string fontName, Action<IntPtr> action)
    {
        using var font = new Font(fontName, 12f, FontStyle.Regular, GraphicsUnit.Pixel);
        var hdc = CreateCompatibleDC(IntPtr.Zero);
        var hfont = font.ToHfont();
        var old = SelectObject(hdc, hfont);
        try
        {
            action(hdc);
        }
        finally
        {
            SelectObject(hdc, old);
            Native.NativeMethods.DeleteObject(hfont);
            DeleteDC(hdc);
        }
    }

    [LibraryImport("gdi32.dll")]
    private static partial uint GetFontUnicodeRanges(IntPtr hdc, IntPtr lpgs);

    [LibraryImport("gdi32.dll")]
    private static partial IntPtr CreateCompatibleDC(IntPtr hdc);

    [LibraryImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool DeleteDC(IntPtr hdc);

    [LibraryImport("gdi32.dll")]
    private static partial IntPtr SelectObject(IntPtr hdc, IntPtr obj);
}
