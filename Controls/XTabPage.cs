using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using XUI.Theming;

namespace XUI.Controls;

/// <summary>
/// A page for <see cref="XTabControl"/> or <see cref="Forms.XTabbedForm"/>.
/// </summary>
[ToolboxItem(true)]
[DefaultProperty(nameof(Text))]
[Designer(typeof(XUI.Design.XTabPageDesigner))]
[Description("A page hosted by XTabControl or XTabbedForm.")]
public class XTabPage : Panel
{
    private Image? _image;
    private bool _showClose = true;
    private string _toolTip = "";
    private Color _accent;
    private bool _customBack;

    public XTabPage()
    {
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw, true);
        base.BackColor = ThemeManager.Current.Window;
        ThemeManager.ThemeChanged += OnThemeChanged;
        Text = "Page";
    }

    /// <summary>
    /// Page background follows the current theme (the form's set theme) unless explicitly set.
    /// </summary>
    public override Color BackColor
    {
        get => base.BackColor;
        set
        {
            _customBack = !value.IsEmpty;
            base.BackColor = value.IsEmpty ? ThemeManager.Current.Window : value;
        }
    }

    private bool ShouldSerializeBackColor() => _customBack;
    public override void ResetBackColor() => BackColor = Color.Empty;

    private void OnThemeChanged(object? sender, EventArgs e)
    {
        if (!IsDisposed && !_customBack)
        {
            base.BackColor = ThemeManager.Current.Window;
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            ThemeManager.ThemeChanged -= OnThemeChanged;
        }

        base.Dispose(disposing);
    }

    public XTabPage(string text) : this() => Text = text;

    [Browsable(true), EditorBrowsable(EditorBrowsableState.Always), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    [Category("Appearance"), Localizable(true), Description("Tab caption.")]
    [AllowNull]
    public override string Text
    {
        get => base.Text;
        set
        {
            base.Text = value;
            Notify();
        }
    }

    [Category("Appearance"), DefaultValue(null), Description("Image shown on the tab.")]
    public Image? Image
    {
        get => _image;
        set
        {
            _image = value;
            Notify();
        }
    }

    [Category("Behavior"), DefaultValue(true), Description("Shows a close button on this tab (when the host shows close buttons).")]
    public bool ShowCloseButton
    {
        get => _showClose;
        set
        {
            _showClose = value;
            Notify();
        }
    }

    [Category("Behavior"), DefaultValue(""), Localizable(true)]
    public string TabToolTip
    {
        get => _toolTip;
        set => _toolTip = value ?? "";
    }

    [Category("Appearance"), Description("Optional color stripe/indicator for this tab only. Empty = host color.")]
    public Color TabAccentColor
    {
        get => _accent;
        set
        {
            _accent = value;
            Notify();
        }
    }

    private bool ShouldSerializeTabAccentColor() => !_accent.IsEmpty;
    private void ResetTabAccentColor() => TabAccentColor = Color.Empty;

    /// <summary>
    /// Makes this the selected page of its host.
    /// </summary>
    public void SelectTab() => (Parent as IXTabHost)?.SelectPage(this);

    private void Notify() => (Parent as IXTabHost)?.OnPageChanged(this);

    // Pages are positioned by their host.
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public override DockStyle Dock
    {
        get => base.Dock;
        set => base.Dock = value;
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public override AnchorStyles Anchor
    {
        get => base.Anchor;
        set => base.Anchor = value;
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public new Point Location
    {
        get => base.Location;
        set => base.Location = value;
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public new Size Size
    {
        get => base.Size;
        set => base.Size = value;
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public new bool Visible
    {
        get => base.Visible;
        set => base.Visible = value;
    }

    public override string ToString() => $"XTabPage: {Text}";
}
