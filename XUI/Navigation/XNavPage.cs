using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;

namespace XUI.Navigation;

/// <summary>
/// A page of <see cref="XNavigationView"/>. Drop controls on it in the designer.
/// </summary>
[ToolboxItem(true)]
[DefaultProperty(nameof(Text))]
[Designer("XUI.Design.XNavPageDesigner, XUI")]
[Description("A page hosted by XNavigationView.")]
public class XNavPage : Panel
{
    private string _glyph = "E80F";
    private string _badge = "";
    private string _header = "";
    private string _toolTip = "";
    private Image? _image;
    private bool _footer;

    public XNavPage()
    {
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Text = "Page";
        Padding = new Padding(32, 8, 32, 16);
    }

    public XNavPage(string text, string glyph = "E80F") : this()
    {
        Text = text;
        _glyph = glyph;
    }

    [Browsable(true), EditorBrowsable(EditorBrowsableState.Always), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    [Category("Appearance"), Localizable(true), AllowNull]
    public override string Text
    {
        get => base.Text;
        set
        {
            base.Text = value;
            Notify();
        }
    }

    [TypeConverter(typeof(XUI.Icons.GlyphNameConverter))]
    [Category("Appearance"), DefaultValue("E80F"), Description("Icon-font glyph (hex code like E713 or the character).")]
    public string Glyph
    {
        get => _glyph;
        set
        {
            _glyph = value ?? "";
            Notify();
        }
    }

    [Category("Appearance"), DefaultValue(null)]
    public Image? Image
    {
        get => _image;
        set
        {
            _image = value;
            Notify();
        }
    }

    [Category("Appearance"), DefaultValue(""), Localizable(true), Description("Count / label shown on the item.")]
    public string Badge
    {
        get => _badge;
        set
        {
            _badge = value ?? "";
            Notify();
        }
    }

    [Category("Appearance"), DefaultValue(""), Localizable(true), Description("Title shown above the page. Empty = Text.")]
    public string HeaderText
    {
        get => _header;
        set
        {
            _header = value ?? "";
            Notify();
        }
    }

    [Category("Behavior"), DefaultValue(""), Localizable(true)]
    public string ToolTipText
    {
        get => _toolTip;
        set => _toolTip = value ?? "";
    }

    [Category("Layout"), DefaultValue(false), Description("Place the item at the bottom of the pane (e.g. Settings).")]
    public bool IsFooter
    {
        get => _footer;
        set
        {
            _footer = value;
            Notify();
        }
    }

    [DefaultValue(typeof(Padding), "32, 8, 32, 16")]
    public new Padding Padding
    {
        get => base.Padding;
        set => base.Padding = value;
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public override DockStyle Dock
    {
        get => base.Dock;
        set => base.Dock = value;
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

    public void SelectPage() => (Parent as IXNavHost)?.SelectPage(this);
    private void Notify() => (Parent as IXNavHost)?.OnPageChanged(this);
}
