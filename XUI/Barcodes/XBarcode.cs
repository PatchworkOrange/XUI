using System.ComponentModel;
using System.Globalization;
using System.Text;
using XUI.Controls;
using XUI.Theming;

namespace XUI.Barcodes;

/// <summary>
/// Barcode control: QR Code, Code 128, Code 39, EAN-13, EAN-8 and UPC-A, drawn from <see cref="Text"/> as you type
/// it (in the designer too). Modules snap to whole pixels so prints and screens scan cleanly; linear codes can show
/// their digits (EAN / UPC in the retail layout). <see cref="ToBitmap"/>, <see cref="ToSvg"/> and
/// <see cref="SaveImage"/> export it; right-click copies or saves it at run time.
/// </summary>
[ToolboxItem(true)]
[Designer("XUI.Design.XSmartTagDesigner, XUI")]

[Design.SmartTag(nameof(Symbology),
    nameof(Text), nameof(ShowText),
    nameof(ErrorCorrection),
    nameof(ModuleSize),
    nameof(BarHeight),
    nameof(QuietZone),
    nameof(BarColor),
    nameof(SymbolBackColor),
    nameof(UseThemeColors))]
[
    DefaultProperty(nameof(Text)),
    DefaultEvent(nameof(SymbolChanged))]
[Description("QR Code, Code 128, Code 39, EAN-13, EAN-8 and UPC-A barcodes with PNG / SVG export.")]
public partial class XBarcode : XControl
{
    private BarcodeSymbology _symbology = BarcodeSymbology.QRCode;
    private QrErrorCorrection _ecl = QrErrorCorrection.M;
    private bool _showText = true;
    private bool _themeColors;
    private bool _code39Check;
    private int _moduleSize;
    private int _barHeight;
    private int _quiet = -1;
    private int _qrMask = -1;
    private Color _bar = Color.Black;
    private Color _back = Color.White;
    private bool[,]? _matrix;
    private LinearSymbol? _linear;
    private string _error = "";
    private int _version;

    public XBarcode()
    {
        SetStyle(ControlStyles.Selectable, false);
        AnimationDuration = 0;
        base.Text = "https://github.com/";
        Rebuild();
    }

    protected override Size DefaultSize => new(180, 180);

    /// <summary>
    /// Raised when the symbol is re-encoded (text, symbology or options changed).
    /// </summary>
    [Category("Property Changed")]
    public event EventHandler? SymbolChanged;

    #region Properties

    [Category("Barcode"),
        DefaultValue(BarcodeSymbology.QRCode),
        RefreshProperties(RefreshProperties.All)]
    public BarcodeSymbology Symbology
    {
        get => _symbology;

        set
        {
            _symbology = value;
            Rebuild();
        }
    }

    /// <summary>
    /// What the barcode holds: any text for QR, printable ASCII for Code 128, digits for EAN / UPC.
    /// </summary>
    [Category("Barcode"),
        DefaultValue("https://github.com/"),
        Localizable(true),
        Browsable(true),
        EditorBrowsable(EditorBrowsableState.Always)]

    [Editor("System.ComponentModel.Design.MultilineStringEditor, System.Design",
        "System.Drawing.Design.UITypeEditor, System.Drawing")]

    [Description("The data: any text for QR (URLs, Wi-Fi, vCards…)," +
        " ASCII for Code 128, digits for EAN / UPC (the check digit is added).")]

    [System.Diagnostics.CodeAnalysis.AllowNull]
    public override string Text
    {
        get => base.Text;

        set
        {
            base.Text = value ?? "";
            Rebuild();
        }
    }

    [Category("Barcode"), DefaultValue(QrErrorCorrection.M),
        Description("QR only: how much damage the code survives (L 7 %, M 15 %, Q 25 %, H 30 %); " +
        "higher means a denser code.")]
    public QrErrorCorrection ErrorCorrection
    {
        get => _ecl;

        set
        {
            _ecl = value;
            Rebuild();
        }
    }

    [Category("Barcode"),
        DefaultValue(-1),
        Description("QR only: mask pattern 0–7, or -1 to pick the best one.")]
    public int QrMask
    {
        get => _qrMask;

        set
        {
            _qrMask = Math.Clamp(value, -1, 7);
            Rebuild();
        }
    }

    [Category("Barcode"),
        DefaultValue(false),
        Description("Code 39 only: append the modulo-43 check character.")]
    public bool Code39CheckDigit
    {
        get => _code39Check;

        set
        {
            _code39Check = value;
            Rebuild();
        }
    }

    [Category("Appearance"),
        DefaultValue(true),
        Description("Linear codes: print the text (digits) under the bars.")]
    public bool ShowText
    {
        get => _showText;

        set
        {
            _showText = value;
            Invalidate();
        }
    }

    [Category("Layout"),
        DefaultValue(0),
        Description("Pixels per module (logical); 0 fits the control, snapped to whole pixels.")]
    public int ModuleSize
    {
        get => _moduleSize;

        set
        {
            _moduleSize = Math.Max(0, value);
            Invalidate();
        }
    }

    [Category("Layout"),
        DefaultValue(0),
        Description("Linear codes: bar height (logical pixels); 0 fills the control.")]
    public int BarHeight
    {
        get => _barHeight;

        set
        {
            _barHeight = Math.Max(0, value);
            Invalidate();
        }
    }

    [Category("Layout"),
        DefaultValue(-1),
        Description("Quiet zone in modules around the symbol; -1 uses the standard (4 for QR, 10 for Code 128 / 39, 11 + 7 for EAN / UPC).")]
    public int QuietZone
    {
        get => _quiet;

        set
        {
            _quiet = Math.Max(-1, value);
            Invalidate();
        }
    }

    [Category("Appearance"),
        Description("Bars / dark modules (black scans best).")]
    public Color BarColor
    {
        get => _bar;

        set
        {
            _bar = value;
            Invalidate();
        }
    }

    private bool ShouldSerializeBarColor() => _bar != Color.Black;
    private void ResetBarColor() => BarColor = Color.Black;

    [Category("Appearance"),
        Description("Background behind the symbol (white scans best).")]
    public Color SymbolBackColor
    {
        get => _back;

        set
        {
            _back = value;
            Invalidate();
        }
    }

    private bool ShouldSerializeSymbolBackColor() => _back != Color.White;
    private void ResetSymbolBackColor() => SymbolBackColor = Color.White;

    [Category("Appearance"),
        DefaultValue(false),
        Description("Draw in the theme's text / surface colors instead of BarColor / SymbolBackColor (dark themes invert the code; most phone scanners still read it).")]
    public bool UseThemeColors
    {
        get => _themeColors;

        set
        {
            _themeColors = value;
            Invalidate();
        }
    }

    /// <summary>
    /// False when the text can't be encoded with the symbology (see <see cref="ErrorText"/>).
    /// </summary>
    [Browsable(false)]
    public bool IsValid => _error.Length == 0;

    [Browsable(false)]
    public string ErrorText => _error;

    /// <summary>
    /// QR version 1–40 (0 for linear codes).
    /// </summary>
    [Browsable(false)]
    public int QrVersion => _version;

    /// <summary>
    /// The QR module matrix [row, column], or null.
    /// </summary>
    [Browsable(false)]
    public bool[,]? Matrix => _matrix;

    /// <summary>
    /// The linear symbol, or null.
    /// </summary>
    [Browsable(false)]
    public LinearSymbol? Linear => _linear;

    /// <summary>
    /// What is encoded (EAN / UPC with the check digit).
    /// </summary>
    [Browsable(false)]
    public string EncodedText => _linear?.Encoded ?? (_matrix != null ? Text : string.Empty);

    #endregion

    private void Rebuild()
    {
        _matrix = null;
        _linear = null;
        _error = string.Empty;
        _version = 0;

        try
        {
            switch (_symbology)
            {
                case BarcodeSymbology.QRCode:
                    _matrix = QrEncoder.Encode(Text, _ecl, _qrMask, 1, out _version);
                    break;

                case BarcodeSymbology.Code128:
                    _linear = LinearEncoders.Code128(Text);
                    break;

                case BarcodeSymbology.Code39:
                    _linear = LinearEncoders.Code39(Text, _code39Check);
                    break;

                case BarcodeSymbology.EAN13:
                    _linear = LinearEncoders.Ean13(Text.Trim());
                    break;

                case BarcodeSymbology.EAN8:
                    _linear = LinearEncoders.Ean8(Text.Trim());
                    break;

                case BarcodeSymbology.UPCA:
                    _linear = LinearEncoders.UpcA(Text.Trim());
                    break;
            }
        }
        catch (ArgumentException ex)
        {
            _error = ex.Message;
        }

        SymbolChanged?.Invoke(this, EventArgs.Empty);
        Invalidate();
    }

    #region Layout

    private (int Left, int Right) Quiet() => _quiet >= 0
        ? (_quiet, _quiet)
        : _symbology switch
        {
            BarcodeSymbology.QRCode => (4, 4),

            BarcodeSymbology.EAN13 or BarcodeSymbology.UPCA => (11, 7),

            BarcodeSymbology.EAN8 => (7, 7),

            _ => (10, 10),
        };

    /// <summary>
    /// Everything to draw for a canvas size (pixels); <paramref name="module"/> overrides the module size.
    /// </summary>
    private Shapes BuildShapes(Size canvas, int module, Font font, float dpiScale)
    {
        var dark = new List<Rectangle>();
        var texts = new List<(string, Rectangle)>();

        if (!IsValid)
        {
            return new(dark, texts, Rectangle.Empty, _error);
        }

        var (ql, qr) = Quiet();

        if (_matrix is { } m)
        {
            int n = m.GetLength(0);
            int total = n + ql + qr;
            int mod = module > 0
                ? module
                : Math.Min(canvas.Width, canvas.Height) / total;

            if (mod < 1)
            {
                return new(dark, texts, Rectangle.Empty, "Too small to draw this code");
            }

            int x0 = (canvas.Width - total * mod) / 2
                + ql * mod;
            int y0 = (canvas.Height - total * mod) / 2 + ql * mod;

            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    if (!m[y, x])
                    {
                        continue;
                    }

                    int run = 1;

                    while (x + run < n && m[y, x + run])
                    {
                        run++;
                    }

                    dark.Add(new Rectangle(x0 + x * mod, y0 + y * mod, run * mod, mod));
                    x += run - 1;
                }
            }
            return new(dark, texts,
                new Rectangle(x0 - ql * mod, y0 - ql * mod, total * mod, total * mod),
                string.Empty);
        }

        var lin = _linear!;
        int count = lin.Modules.Length;
        int width = count + ql + qr;
        int m1 = module > 0
            ? module
            : canvas.Width / width;

        if (m1 < 1)
        {
            return new(dark, texts, Rectangle.Empty, "Too small to draw this code");
        }

        bool retail = _symbology is BarcodeSymbology.EAN13 or BarcodeSymbology.EAN8 or BarcodeSymbology.UPCA;
        int textH = _showText ? font.Height : 0;
        int pad = (int)Math.Round(4 * dpiScale);

        int barH = _barHeight > 0
            ? (int)Math.Round(_barHeight * dpiScale)
            : Math.Max(m1 * 8, canvas.Height - 2 * pad - textH);

        int totalH = barH + (_showText && !retail
            ? textH + pad / 2 : 0) + (retail && _showText ? textH / 2
            : 0);

        int left = (canvas.Width - width * m1) / 2 + ql * m1;
        int top = Math.Max(0, (canvas.Height - totalH) / 2);

        for (int i = 0; i < count; i++)
        {
            if (!lin.Modules[i])
            {
                continue;
            }

            int run = 1;

            while (i + run < count && lin.Modules[i + run]
                && (lin.Guards.Length == 0 || lin.Guards[i + run]
                == lin.Guards[i]))
            {
                run++;
            }

            bool guard = lin.Guards.Length > 0 && lin.Guards[i];

            int h = retail && _showText
                ? (guard ? barH + textH / 2 : barH - textH / 2)
                : barH;

            dark.Add(new Rectangle(left + i * m1, top, run * m1, h));

            i += run - 1;
        }

        if (_showText)
        {
            foreach (var (t, from, to) in lin.TextRuns)
            {
                int ty = retail
                    ? top + barH - textH / 2 + pad / 4
                    : top + barH + pad / 2;

                texts.Add((t, new Rectangle(left + from * m1, ty,
                    Math.Max(1, (to - from) * m1), textH)));
            }
        }

        return new(dark,
            texts,
            new Rectangle(left - ql * m1, top, width * m1, totalH),
            string.Empty);
    }

    #endregion

    #region Painting and export

    private (Color Bar, Color Back) Colors() => _themeColors
        ? (Theme.Text, Theme.Surface)
        : (_bar, _back);

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        var (bar, back) = Colors();

        using (var bb = new SolidBrush(back))
        {
            g.FillRectangle(bb, ClientRectangle);
        }

        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.None;

        var shapes = BuildShapes(ClientSize, _moduleSize > 0
            ? S(_moduleSize)
            : 0, Font, DeviceDpi / 96f);

        if (shapes.Error.Length > 0)
        {
            TextRenderer.DrawText(
                g,
                shapes.Error,
                Font,
                Rectangle.Inflate(ClientRectangle, -S(8), -S(8)),
                ColorUtil.Blend(bar, back, 0.45f),
                TextFormatFlags.HorizontalCenter
                | TextFormatFlags.VerticalCenter
                | TextFormatFlags.WordBreak
                | TextFormatFlags.NoPrefix);

            return;
        }

        using (var b = new SolidBrush(bar))
        {
            foreach (var r in shapes.Dark)
            {
                g.FillRectangle(b, r);
            }
        }

        foreach (var (t, r) in shapes.Texts)
        {
            TextRenderer.DrawText(
                g,
                t,
                Font,
                r,
                bar,
                TextFormatFlags.HorizontalCenter
                | TextFormatFlags.Top
                | TextFormatFlags.NoPadding
                | TextFormatFlags.NoPrefix
                | TextFormatFlags.NoClipping);
        }
    }

    /// <summary
    /// >The symbol as a bitmap with <paramref name="moduleSize"/> pixels per module (quiet zone included).
    /// </summary>
    public Bitmap ToBitmap(int moduleSize = 4)
    {
        moduleSize = Math.Max(1, moduleSize);

        var (bar, back) = Colors();
        var size = SymbolPixelSize(moduleSize);
        var bmp = new Bitmap(Math.Max(1, size.Width),
            Math.Max(1, size.Height),
            System.Drawing.Imaging.PixelFormat.Format24bppRgb);

        using var g = Graphics.FromImage(bmp);
        g.Clear(back);

        var shapes = BuildShapes(size, moduleSize, Font, 1f);
        using (var b = new SolidBrush(bar))
        {
            foreach (var r in shapes.Dark)
            {
                g.FillRectangle(b, r);
            }
        }
        foreach (var (t, r) in shapes.Texts)
        {
            TextRenderer.DrawText(
                g,
                t,
                Font,
                r,
                bar,
                back,
                TextFormatFlags.HorizontalCenter
                | TextFormatFlags.Top
                | TextFormatFlags.NoPadding
                | TextFormatFlags.NoPrefix
                | TextFormatFlags.NoClipping);
        }

        return bmp;
    }

    /// <summary>
    /// The exported image size for a module size (pixels).
    /// </summary>
    public Size SymbolPixelSize(int moduleSize)
    {
        var (ql, qr) = Quiet();
        if (_matrix is { } m)
        {
            int s = (m.GetLength(0) + ql + qr) * moduleSize;
            return new Size(s, s);
        }

        if (_linear is { } l)
        {
            int textH = _showText
                ? Font.Height
                : 0;

            int h = _barHeight > 0
                ? _barHeight
                : Math.Max(moduleSize * 40, 50);

            return new Size((l.Modules.Length + ql + qr) * moduleSize, h + textH + 8);
        }

        return new Size(1, 1);
    }

    /// <summary>
    /// The symbol as SVG (one rectangle per run of dark modules; text as SVG text).
    /// </summary>
    public string ToSvg(int moduleSize = 4)
    {
        var (bar, back) = Colors();

        var size = SymbolPixelSize(Math.Max(1, moduleSize));

        var shapes = BuildShapes(size, Math.Max(1, moduleSize), Font, 1f);

        static string Hex(Color c) => $"#{c.R:X2}{c.G:X2}{c.B:X2}";

        var sb = new StringBuilder();
        sb.Append(CultureInfo.InvariantCulture,
            $"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{size
            .Width}\" height=\"{size.Height}\" viewBox=\"0 0 {size
            .Width} {size
            .Height}\" shape-rendering=\"crispEdges\">");

        sb.Append(CultureInfo.InvariantCulture,
            $"<rect width=\"100%\" height=\"100%\" fill=\"{Hex(back)}\"/><path fill=\"{Hex(bar)}\" d=\"");

        foreach (var r in shapes.Dark)
        {
            sb.Append(CultureInfo.InvariantCulture,
                $"M{r.X} {r.Y}h{r.Width}v{r.Height}h-{r.Width}z");
        }

        sb.Append("\"/>");

        foreach (var (t, r) in shapes.Texts)
        {
            sb.Append(CultureInfo.InvariantCulture,
                $"<text x=\"{r.X + r.Width / 2}\" y=\"{r.Y
                + Font.Height * 0.8f:0.#}\" font-family=\"{Font
                .FontFamily.Name}\" font-size=\"{Font
                .Height * 0.75f:0.#}\" text-anchor=\"middle\" fill=\"{Hex(bar)}\">{System
                .Security.SecurityElement.Escape(t)}</text>");
        }

        sb.Append("</svg>");
        return sb.ToString();
    }

    /// <summary>
    /// Saves as PNG, BMP, JPEG or SVG (by the file extension)
    /// .
    /// </summary>
    public void SaveImage(string path, int moduleSize = 4)
    {
        string ext = Path.GetExtension(path).ToLowerInvariant();
        if (ext == ".svg")
        {
            File.WriteAllText(path, ToSvg(moduleSize));
            return;
        }

        using var bmp = ToBitmap(moduleSize);

        bmp.Save(path, ext switch
        {
            ".bmp" => System.Drawing.Imaging.ImageFormat.Bmp,
            ".jpg" or ".jpeg" => System.Drawing.Imaging.ImageFormat.Jpeg,

            _ => System.Drawing.Imaging.ImageFormat.Png
        });
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Right || DesignMode || !IsValid)
        {
            return;
        }

        var menu = new XContextMenuStrip();
        menu.Items.Add(new ToolStripMenuItem("Copy image", null, (_, _) =>
        {
            using var b = ToBitmap(8);
            Clipboard.SetImage(b);
        }));

        menu.Items.Add(new ToolStripMenuItem("Save image…", null, (_, _) =>
        {
            using var d = new SaveFileDialog
            {
                Filter = "PNG image|*.png|SVG image|*.svg|Bitmap|*.bmp",

                FileName = _symbology == BarcodeSymbology.QRCode ? "qr-code.png" : "barcode.png"
            };

            if (d.ShowDialog(FindForm()) == DialogResult.OK)
            {
                SaveImage(d.FileName, 8);
            }
        }));

        menu.Items.Add(new ToolStripMenuItem("Copy text", null, (_, _) =>
        Clipboard.SetText(EncodedText)));

        menu.Closed += (_, _) => BeginInvoke(menu.Dispose);
        menu.Show(this, e.Location);
    }

    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        Invalidate();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        Invalidate();
    }

    #endregion
}
