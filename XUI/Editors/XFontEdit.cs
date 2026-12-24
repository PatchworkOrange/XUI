using System.ComponentModel;
using System.Drawing.Text;
using XUI.Controls;
using XUI.Drawing;

namespace XUI.Editors;

/// <summary>
/// Font family picker. The drop-down lists every installed family drawn in its own face, recently used fonts first,
/// with a search box. Typing in the box autocompletes family names.
/// </summary>
[ToolboxItem(true)]
[DefaultEvent(nameof(FontNameChanged)), DefaultProperty(nameof(FontName))]
[Designer("XUI.Design.XSmartTagDesigner, XUI")]
[Design.SmartTag(nameof(FontName), nameof(ShowFontPreview), nameof(PreviewText), nameof(ShowRecentFonts), nameof(MaxRecentFonts))]
[Description("Font family picker with live previews, recent fonts and search.")]
public class XFontEdit : XEditBase
{
    private static string[]? s_families;
    private static readonly Dictionary<(string, int), Font?> s_previewFonts = [];
    private string _fontName = "Segoe UI";
    private string _preview = "";
    private bool _showPreview = true;
    private bool _showRecent = true;
    private int _maxRecent = 5;
    private int _popupHeight = 360;
    private readonly List<string> _recent = [];

    public XFontEdit()
    {
        SetBoxText(_fontName);
        if (Box is TextBox tb)
        {
            tb.AutoCompleteMode = AutoCompleteMode.SuggestAppend;
            tb.AutoCompleteSource = AutoCompleteSource.CustomSource;
        }
    }

    protected override Size DefaultSize => new(220, 34);
    protected override int ButtonCount => 1;
    protected override bool CreatesPopup => true;
    protected override int LeadingWidth => S(24);

    public event EventHandler? FontNameChanged;

    /// <summary>
    /// All installed font families, sorted.
    /// </summary>
    public static IReadOnlyList<string> InstalledFamilies
    {
        get
        {
            if (s_families != null)
            {
                return s_families;
            }

            using var fonts = new InstalledFontCollection();
            return s_families = fonts.Families
                .Select(f => f.Name)
                .Where(n => n.Length > 0)
                .Distinct()
                .OrderBy(n => n, StringComparer.CurrentCultureIgnoreCase)
                .ToArray();
        }
    }

    [Category("Data"), DefaultValue("Segoe UI"), Description("The selected font family.")]
    public string FontName
    {
        get => _fontName;
        set
        {
            value ??= "";
            if (_fontName == value)
            {
                return;
            }

            _fontName = value;
            if (!IsSettingText && Box.Text != value)
            {
                SetBoxText(value);
            }

            if (value.Length > 0 && IsInstalled(value))
            {
                RememberRecent(value);
            }

            Invalidate();
            FontNameChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>
    /// A font of the selected family at the given size (null when the family isn't installed).
    /// </summary>
    public Font? CreateSelectedFont(float emSize, FontStyle style = FontStyle.Regular)
    {
        if (!IsInstalled(_fontName))
        {
            return null;
        }

        try
        {
            return new Font(_fontName, emSize, style);
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    [Category("Appearance"), DefaultValue(true), Description("Draw each family name in its own font.")]
    public bool ShowFontPreview
    {
        get => _showPreview;
        set => _showPreview = value;
    }

    [Category("Appearance"), DefaultValue(""), Localizable(true), Description("Sample text shown beside each name (empty = only the name, drawn in the font).")]
    public string PreviewText
    {
        get => _preview;
        set => _preview = value ?? "";
    }

    [Category("Behavior"), DefaultValue(true)]
    public bool ShowRecentFonts
    {
        get => _showRecent;
        set => _showRecent = value;
    }

    [Category("Behavior"), DefaultValue(5)]
    public int MaxRecentFonts
    {
        get => _maxRecent;
        set
        {
            _maxRecent = Math.Clamp(value, 0, 20);
            TrimRecent();
        }
    }

    [Category("Layout"), DefaultValue(360)]
    public int PopupHeight
    {
        get => _popupHeight;
        set => _popupHeight = Math.Clamp(value, 120, 1200);
    }

    /// <summary>
    /// Recently picked families, newest first (save and restore it between runs if you like).
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IReadOnlyList<string> RecentFonts
    {
        get => _recent;
        set
        {
            _recent.Clear();
            _recent.AddRange((value ?? []).Where(IsInstalled).Distinct());
            TrimRecent();
        }
    }

    public static bool IsInstalled(string name) => InstalledFamilies.Contains(name, StringComparer.OrdinalIgnoreCase);

    private void RememberRecent(string name)
    {
        _recent.RemoveAll(r => string.Equals(r, name, StringComparison.OrdinalIgnoreCase));
        _recent.Insert(0, InstalledFamilies.First(f => string.Equals(f, name, StringComparison.OrdinalIgnoreCase)));
        TrimRecent();
    }

    private void TrimRecent()
    {
        if (_recent.Count > _maxRecent)
        {
            _recent.RemoveRange(_maxRecent, _recent.Count - _maxRecent);
        }
    }

    internal static Font? PreviewFont(string family, int pixelHeight)
    {
        var key = (family, pixelHeight);
        if (s_previewFonts.TryGetValue(key, out var f))
        {
            return f;
        }

        try
        {
            var ff = new FontFamily(family);
            var style = ff.IsStyleAvailable(FontStyle.Regular)
                ? FontStyle.Regular
                : ff.IsStyleAvailable(FontStyle.Bold) ? FontStyle.Bold : FontStyle.Italic;
            f = new Font(ff, pixelHeight, style, GraphicsUnit.Pixel);
        }
        catch (ArgumentException)
        {
            f = null;
        }

        return s_previewFonts[key] = f;
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        if (Box is TextBox tb && !DesignMode && tb.AutoCompleteCustomSource.Count == 0)
        {
            tb.AutoCompleteCustomSource.AddRange(InstalledFamilies.ToArray());
        }
    }

    protected override void OnBoxTextChanged()
    {
        if (IsSettingText)
        {
            return;
        }

        var match = InstalledFamilies.FirstOrDefault(f => string.Equals(f, Box.Text.Trim(), StringComparison.OrdinalIgnoreCase));
        if (match != null)
        {
            FontName = match;
        }
    }

    protected override void OnBoxFocusChanged(bool focused)
    {
        if (!focused && !IsInstalled(Box.Text.Trim()))
        {
            SetBoxText(_fontName); // revert junk
        }
    }

    protected override void PaintLeading(Graphics g, Rectangle r)
    {
        var f = PreviewFont(_fontName, S(16));
        TextRenderer.DrawText(
            g,
            "A",
            f ?? Font,
            r,
            IsInstalled(_fontName) ? EffectiveText : Theme.Danger,
            TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding);
    }

    protected override void PaintButton(Graphics g, int index, Rectangle b, Color glyph, bool hot, bool pressed) =>
        Painter.Chevron(g, glyph, b, S(8f), IsDropDownOpen ? ArrowDirection.Up : ArrowDirection.Down, S(1.4f));

    protected override void OnButtonClick(int index) => ToggleDropDown();

    protected override void OnBoxKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Down && !IsDropDownOpen)
        {
            ShowDropDown();
            e.SuppressKeyPress = true;
            return;
        }

        base.OnBoxKeyDown(e);
    }

    protected override Control? CreatePopupContent()
    {
        var t = Theme;
        int w = Math.Max(Width, S(300));
        int h = S(_popupHeight);
        var panel = new XPanel
        {
            Size = new Size(w, h),
            CornerRadius = 0,
            Padding = new Padding(1),
            BorderColor = t.MenuBorder,
            FillColor = t.MenuBack
        };
        var search = new XTextBox
        {
            PlaceholderText = "Search fonts...",
            ShowClearButton = true,
            Bounds = new Rectangle(S(6), S(6), w - S(12), S(32))
        };
        var list = new XItemList
        {
            Bounds = new Rectangle(1, S(44), w - 2, h - S(45)),
            RowHeight = _showPreview ? 32 : 26
        };
        string preview = _preview;
        bool showPreview = _showPreview;
        list.DrawItem = (g, item, r, fore) =>
        {
            int pad = S(10);
            var nameFont = showPreview ? PreviewFont(item.Text, S(17)) ?? Font : Font;
            bool symbol = showPreview && IsSymbolFont(item.Text);
            if (preview.Length == 0 && !symbol)
            {
                TextRenderer.DrawText(
                    g,
                    item.Text,
                    nameFont,
                    Rectangle.FromLTRB(r.Left + pad, r.Top, r.Right - pad, r.Bottom),
                    fore,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                return;
            }

            // name in the UI font, sample in the family (symbol fonts can't spell their own name)
            int split = r.Left + (r.Width - pad * 2) * 5 / 11;
            TextRenderer.DrawText(
                g,
                item.Text,
                Font,
                Rectangle.FromLTRB(r.Left + pad, r.Top, split, r.Bottom),
                fore,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(
                g,
                preview.Length > 0 ? preview : "AaBbCc 123",
                nameFont,
                Rectangle.FromLTRB(split + pad, r.Top, r.Right - pad, r.Bottom),
                fore,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        };

        void Fill()
        {
            var q = search.Text.Trim();
            var items = new List<XItemList.Item>();
            if (q.Length == 0 && _showRecent && _recent.Count > 0)
            {
                items.Add(new XItemList.Item("Recently used", IsHeader: true));
                items.AddRange(_recent.Select(r => new XItemList.Item(r)));
                items.Add(new XItemList.Item("All fonts", IsHeader: true));
            }

            items.AddRange(InstalledFamilies
                .Where(f => q.Length == 0 || f.Contains(q, StringComparison.CurrentCultureIgnoreCase))
                .Select(f => new XItemList.Item(f)));
            list.Items = items;
            int sel = items.FindIndex(i => !i.IsHeader
                && string.Equals(i.Text, q.Length == 0 ? _fontName : i.Text, StringComparison.OrdinalIgnoreCase));
            list.SelectedIndex = sel;
            list.EnsureVisible(sel);
        }

        Fill();

        void Choose()
        {
            if (list.SelectedItem is { IsHeader: false } it)
            {
                FontName = it.Text;
            }

            CloseDropDown();
        }

        search.TextChanged += (_, _) => Fill();
        search.KeyDown += (_, e) =>
        {
            switch (e.KeyCode)
            {
                case Keys.Down:
                    list.MoveSelection(1);
                    e.SuppressKeyPress = true;
                    break;
                case Keys.Up:
                    list.MoveSelection(-1);
                    e.SuppressKeyPress = true;
                    break;
                case Keys.PageDown:
                    list.MoveSelection(list.VisibleRows);
                    e.SuppressKeyPress = true;
                    break;
                case Keys.PageUp:
                    list.MoveSelection(-list.VisibleRows);
                    e.SuppressKeyPress = true;
                    break;
                case Keys.Enter:
                    Choose();
                    e.SuppressKeyPress = true;
                    break;
                case Keys.Escape:
                    CloseDropDown();
                    e.SuppressKeyPress = true;
                    break;
            }
        };
        list.ItemClick += (_, _) => Choose();
        panel.Controls.Add(search);
        panel.Controls.Add(list);
        panel.HandleCreated += (_, _) => panel.BeginInvoke(() => search.Focus());
        return panel;
    }

    private static readonly HashSet<string> s_symbolFonts = new(StringComparer.OrdinalIgnoreCase)
        {
            "Symbol",
            "Webdings",
            "Wingdings",
            "Wingdings 2",
            "Wingdings 3",
            "Marlett",
            "MT Extra",
            "Segoe MDL2 Assets",
            "Segoe Fluent Icons",
            "HoloLens MDL2 Assets",
            "Bookshelf Symbol 7",
            "MS Reference Specialty" };

    private static bool IsSymbolFont(string family) => s_symbolFonts.Contains(family);
}
