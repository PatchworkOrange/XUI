using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using XUI.Design;
using XUI.Icons;

namespace XUI.Ribbon;

[ToolboxItem(false)]
[Designer(typeof(XBackstageTabDesigner))]
[DefaultProperty("Text")]
[DefaultEvent("Click")]
public class XBackstageTab : Panel
{
    private string _glyph = "";

    private BackstageItemKind _kind;

    private bool _footer;

    [Browsable(true)]
    [EditorBrowsable(EditorBrowsableState.Always)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    [Category("Appearance")]
    [Localizable(true)]
    public override string Text
    {
        get
        {
            return base.Text;
        }
        [param: AllowNull]
        set
        {
            base.Text = value;
            Notify();
        }
    }

    [TypeConverter(typeof(GlyphNameConverter))]
    [Category("Appearance")]
    [DefaultValue("")]
    [Description("Icon-font glyph shown in the navigation pane.")]
    public string Glyph
    {
        get
        {
            return _glyph;
        }
        set
        {
            _glyph = value ?? "";
            Notify();
        }
    }

    [Category("Behavior")]
    [DefaultValue(BackstageItemKind.Tab)]
    [Description("Tab = a page of content; Command = runs Click and closes the backstage.")]
    public BackstageItemKind Kind
    {
        get
        {
            return _kind;
        }
        set
        {
            _kind = value;
            Notify();
        }
    }

    [Category("Layout")]
    [DefaultValue(false)]
    [Description("Place at the bottom of the navigation pane (Options, Exit).")]
    public bool IsFooter
    {
        get
        {
            return _footer;
        }
        set
        {
            _footer = value;
            Notify();
        }
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public override DockStyle Dock
    {
        get
        {
            return base.Dock;
        }
        set
        {
            base.Dock = value;
        }
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public new Point Location
    {
        get
        {
            return base.Location;
        }
        set
        {
            base.Location = value;
        }
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public new Size Size
    {
        get
        {
            return base.Size;
        }
        set
        {
            base.Size = value;
        }
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public new bool Visible
    {
        get
        {
            return base.Visible;
        }
        set
        {
            base.Visible = value;
        }
    }

    public XBackstageTab()
    {
        SetStyle(ControlStyles.ResizeRedraw | ControlStyles.OptimizedDoubleBuffer, value: true);
        Padding = new Padding(0, 4, 24, 16);
    }

    public XBackstageTab(string text, BackstageItemKind kind = BackstageItemKind.Tab)
        : this()
    {
        Text = text;
        _kind = kind;
    }

    private void Notify()
    {
        (Parent as XBackstageView)?.Invalidate();
    }

    internal void RaiseClick()
    {
        OnClick(EventArgs.Empty);
    }
}
