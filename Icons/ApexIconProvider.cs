using System.ComponentModel;
using System.Reflection;
using XUI.Navigation;
using XUI.Theming;

namespace XUI.Icons;

/// <summary>
/// Gives every menu item, toolbar button, status label — and any control with an <c>Image</c> property (buttons,
/// labels, picture boxes…) — an <c>IconGlyph</c> and <c>IconColor</c> in the Properties window. Pick a glyph from the
/// icon library and the provider renders it at the right size, recolours it when the theme changes, and keeps the
/// generated bitmap out of the designer file (only the glyph code is saved).
/// </summary>
[ToolboxItem(true)]
[ProvideProperty("IconGlyph", typeof(Component))]
[ProvideProperty("IconColor", typeof(Component))]
[Description("Icon-font glyphs (with theme colours) for menu items, toolbar buttons and controls.")]
[Designer(typeof(XUI.Design.XComponentSmartTagDesigner))]
[XUI.Design.SmartTag("IconSize", "GlyphFill", "DefaultColor")]
public partial class XIconProvider : Component, IExtenderProvider
{
    private readonly Dictionary<Component, Entry> _entries = [];
    private int _iconSize;
    private float _fill = 0.85f;
    private Color _defaultColor = Color.Empty;

    public XIconProvider() => ThemeManager.ThemeChanged += OnThemeChanged;
    public XIconProvider(IContainer container) : this() => container.Add(this);

    public bool CanExtend(object extendee) => extendee switch
    {
        ToolStripItem => true,
        Form => false,
        Control c => ImageProperty(c) != null,
        _ => false,
    };

    private static PropertyInfo? ImageProperty(object o)
    {
        var p = o.GetType().GetProperty("Image", BindingFlags.Public | BindingFlags.Instance);
        return p is { CanWrite: true } && p.PropertyType == typeof(Image) ? p : null;
    }

    [Category("Appearance"), DefaultValue(0), Description("Icon size in pixels; 0 = the tool strip's ImageScalingSize (16 at 100% for controls).")]
    public int IconSize
    {
        get => _iconSize;
        set
        {
            _iconSize = Math.Clamp(value, 0, 256);
            RefreshAll();
        }
    }

    [Category("Appearance"), DefaultValue(0.85f), Description("Glyph height as a fraction of the icon size.")]
    public float GlyphFill
    {
        get => _fill;
        set
        {
            _fill = Math.Clamp(value, 0.3f, 1f);
            RefreshAll();
        }
    }

    [Category("Appearance"), Description("Colour for icons without their own IconColor; empty = the theme's text colour.")]
    public Color DefaultColor
    {
        get => _defaultColor;
        set
        {
            _defaultColor = value;
            RefreshAll();
        }
    }

    private bool ShouldSerializeDefaultColor() => !_defaultColor.IsEmpty;
    private void ResetDefaultColor() => DefaultColor = Color.Empty;

    // ---- extender properties ----

    [Category("Appearance"), DefaultValue(""), Description("Icon-font glyph (hex code, icon name or character). Click … to pick from the icon library.")]
    [TypeConverter(typeof(XUI.Icons.GlyphNameConverter))]
    public string GetIconGlyph(Component component) => _entries.TryGetValue(component, out var e) ? e.Glyph : "";

    public void SetIconGlyph(Component component, string? value)
    {
        value ??= "";
        var e = GetEntry(component, value.Length > 0);
        if (e == null)
        {
            return;
        }

        e.Glyph = value;
        Apply(component, e);
    }

    [Category("Appearance"), Description("This icon's colour (empty = the provider's DefaultColor / theme text).")]
    public Color GetIconColor(Component component) => _entries.TryGetValue(component, out var e) ? e.Color : Color.Empty;

    public void SetIconColor(Component component, Color value)
    {
        var e = GetEntry(component, !value.IsEmpty);
        if (e == null)
        {
            return;
        }

        e.Color = value;
        Apply(component, e);
    }

    private bool ShouldSerializeIconColor(Component component) => !GetIconColor(component).IsEmpty;
    private void ResetIconColor(Component component) => SetIconColor(component, Color.Empty);

    /// <summary>
    /// Sets a glyph in code: <c>icons.SetIcon(cutMenuItem, XIcons.Cut)</c>.
    /// </summary>
    public void SetIcon(Component component, string glyph, Color color = default)
    {
        SetIconGlyph(component, glyph);
        if (!color.IsEmpty)
        {
            SetIconColor(component, color);
        }
    }

    /// <summary>
    /// Components that currently have a glyph.
    /// </summary>
    [Browsable(false)]
    public IEnumerable<Component> Extended => _entries.Where(kv => kv.Value.Glyph.Length > 0).Select(kv => kv.Key);

    private Entry? GetEntry(Component c, bool create)
    {
        if (_entries.TryGetValue(c, out var e))
        {
            return e;
        }

        if (!create)
        {
            return null;
        }

        _entries[c] = e = new Entry();
        c.Disposed += (_, _) =>
        {
            if (_entries.Remove(c, out var old))
            {
                old.Generated?.Dispose();
            }
        };
        // the size comes from the owning strip, which InitializeComponent may assign after the glyph
        if (c is ToolStripItem ti)
        {
            ti.OwnerChanged += (_, _) =>
            {
                if (_entries.TryGetValue(c, out var x) && x.Glyph.Length > 0)
                {
                    Apply(c, x);
                }
            };
        }
        else if (c is Control ctl)
        {
            ctl.DpiChangedAfterParent += (_, _) =>
            {
                if (_entries.TryGetValue(c, out var x) && x.Glyph.Length > 0)
                {
                    Apply(c, x);
                }
            };
        }

        if (c.Site is { DesignMode: true })
        {
            TypeDescriptor.AddProvider(new GeneratedImageFilter(this, c), c);
        }

        return e;
    }

    // ---- rendering ----

    private int SizeFor(Component c)
    {
        if (_iconSize > 0)
        {
            return _iconSize;
        }

        return c switch
        {
            ToolStripItem { Owner: { } owner } => owner.ImageScalingSize.Height,
            Control ctl => ctl.LogicalToDeviceUnits(16),
            _ => 16,
        };
    }

    private Color ColorFor(Entry e) => !e.Color.IsEmpty ? e.Color : !_defaultColor.IsEmpty ? _defaultColor : ThemeManager.Current.Text;

    /// <summary>
    /// The bitmap the provider generated for this component (null when it has no glyph).
    /// </summary>
    public Image? GetGeneratedImage(Component component) => _entries.TryGetValue(component, out var e) ? e.Generated : null;

    internal bool IsGenerated(Component c, object? image) => image != null
        && _entries.TryGetValue(c, out var e)
        && ReferenceEquals(e.Generated, image);

    private void Apply(Component c, Entry e)
    {
        var old = e.Generated;
        Image? current = c is ToolStripItem ti ? ti.Image : c is Control ctl ? ImageProperty(ctl)?.GetValue(ctl) as Image : null;
        // only replace an image we generated ourselves (or none); a designer-set Image wins
        if (current != null && !ReferenceEquals(current, old))
        {
            return;
        }

        e.Generated = GlyphPainter.Resolve(e.Glyph).Length == 0 ? null : XIcons.Render(e.Glyph, SizeFor(c), ColorFor(e), _fill);
        switch (c)
        {
            case ToolStripItem item:
                item.Image = e.Generated;
                break;
            case Control control:
                ImageProperty(control)?.SetValue(control, e.Generated);
                break;
        }

        old?.Dispose();
    }

    /// <summary>
    /// Re-renders every icon (theme change, size change).
    /// </summary>
    public void RefreshAll()
    {
        foreach (var (c, e) in _entries.ToList())
        {
            if (e.Glyph.Length > 0 || e.Generated != null)
            {
                Apply(c, e);
            }
        }
    }

    private void OnThemeChanged(object? sender, EventArgs e) => RefreshAll();

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            ThemeManager.ThemeChanged -= OnThemeChanged;
            foreach (var e in _entries.Values)
            {
                e.Generated?.Dispose();
            }

            _entries.Clear();
        }

        base.Dispose(disposing);
    }
}
