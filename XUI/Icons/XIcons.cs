using System.Drawing.Drawing2D;
using System.Drawing.Text;
using XUI.Navigation;

namespace XUI.Icons;

public static partial class XIcons
{
    public const string SymbolFontName = "Segoe UI Symbol";

    private static IconInfo[]? _all;
    private static Dictionary<string, IconInfo>? _byName;
    private static Dictionary<int, IconInfo>? _byCode;

    /// <summary>
    /// Every named icon: the Fluent set first, then the Unicode symbols.
    /// </summary>
    public static IReadOnlyList<IconInfo> All => _all ??= [.. CreateFluentCatalog(), .. CreateSymbolCatalog()];

    /// <summary>
    /// Distinct categories in display order.
    /// </summary>
    public static IReadOnlyList<string> Categories => [.. All.Select(i => i.Category).Distinct().Order(StringComparer.Ordinal)];

    public static IEnumerable<IconInfo> SearchCatalog(string? query, string? category = null, IconSet? set = null) =>
        All.Where(i => (set == null || i.Set == set)
            && (string.IsNullOrEmpty(category) || i.Category == category)
            && i.Matches(query ?? ""));

    /// <summary>
    /// Finds an icon by name (case-insensitive); the Fluent set wins over a symbol of the same name.
    /// </summary>
    public static IconInfo? Find(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        if (_byName == null)
        {
            var d = new Dictionary<string, IconInfo>(StringComparer.OrdinalIgnoreCase);
            foreach (var i in All)
            {
                d.TryAdd(i.Name, i);
            }

            _byName = d;
        }

        return _byName.GetValueOrDefault(name.Trim());
    }

    /// <summary>
    /// Finds the named entry for a code point, if it has one.
    /// </summary>
    public static IconInfo? FromCode(int code)
    {
        if (_byCode == null)
        {
            var d = new Dictionary<int, IconInfo>();
            foreach (var i in All)
            {
                d.TryAdd(i.Code, i);
            }

            _byCode = d;
        }

        return _byCode.GetValueOrDefault(code);
    }

    /// <summary>
    /// Finds the named entry for a glyph string (character, hex code or name).
    /// </summary>
    public static IconInfo? FromGlyph(string? glyph)
    {
        var s = GlyphPainter.Resolve(glyph);
        return s.Length > 0 ? FromCode(char.ConvertToUtf32(s, 0)) : null;
    }

    /// <summary>
    /// True for private-use code points, which only the icon font has.
    /// </summary>
    public static bool IsIconFontCode(int code) => code is >= 0xE000 and <= 0xF8FF;

    // ---- rendering cache ----

    private static readonly Dictionary<(string, int, int, bool), Bitmap> Cache = [];

    private static readonly LinkedList<(string, int, int, bool)> Order = new();

    private const int CacheLimit = 600;

    /// <summary>
    /// A cached, anti-aliased rendering of a glyph (character, hex code or name) at <paramref name="size"/> pixels square.
    /// The bitmap is owned by the cache; do not dispose it. Use <see cref="Render"/> for a bitmap you own.
    /// </summary>
    public static Bitmap GetImage(string? glyph, int size, global::System.Drawing.Color color, bool disabled = false)
    {
        var s = GlyphPainter.Resolve(glyph);
        size = Math.Clamp(size, 4, 512);
        var key = (s, size, color.ToArgb(), disabled);
        if (Cache.TryGetValue(key, out var bmp))
        {
            return bmp;
        }

        bmp = Render(s, size, disabled ? global::System.Drawing.Color.FromArgb(color.A / 5 * 2, color) : color);
        Cache[key] = bmp;
        Order.AddLast(key);
        while (Order.Count > CacheLimit)
        {
            var old = Order.First!.Value;
            Order.RemoveFirst();
            Cache.Remove(old);
        } // evicted bitmaps are left to the GC: a caller may still be showing one

        return bmp;
    }

    /// <summary>
    /// Renders a glyph to a new bitmap the caller owns.
    /// </summary>
    public static Bitmap Render(string? glyph, int size, global::System.Drawing.Color color, float fill = 0.8f)
    {
        var s = GlyphPainter.Resolve(glyph);
        var bmp = new Bitmap(Math.Max(1, size), Math.Max(1, size), global::System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
        if (s.Length == 0)
        {
            return bmp;
        }

        using var g = Graphics.FromImage(bmp);
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var b = new SolidBrush(color);
        using var sf = new StringFormat(StringFormat.GenericTypographic)
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center,
            FormatFlags = StringFormatFlags.NoClip
        };
        var font = GlyphPainter.GetFontFor(s, size * fill);
        g.DrawString(s, font, b, new RectangleF(0, 0, size, size), sf);
        return bmp;
    }

    /// <summary>
    /// Drops every cached image (e.g. after a theme change that alters colours).
    /// </summary>
    public static void ClearCache()
    {
        Cache.Clear();
        Order.Clear();
    }
}
