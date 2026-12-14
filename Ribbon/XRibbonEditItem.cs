using System.ComponentModel;

namespace XUI.Ribbon;

public abstract class XRibbonEditItem : XRibbonItem
{
    private int _editWidth = 110;

    private bool _showCaption = true;

    internal Control? _editor;

    [Category("Layout")]
    [DefaultValue(RibbonItemSize.Small)]
    [Description("Editors always sit in the small-item rows.")]
    public new RibbonItemSize Size
    {
        get
        {
            return base.Size;
        }
        set
        {
            base.Size = RibbonItemSize.Small;
        }
    }

    [Category("Layout")]
    [Description("Width of the editor (logical pixels).")]
    public int EditWidth
    {
        get
        {
            return _editWidth;
        }
        set
        {
            _editWidth = Math.Clamp(value, 30, 600);
            ChangedPublic();
        }
    }

    [Category("Appearance")]
    [DefaultValue(true)]
    [Description("Show the icon and text before the editor (adaptive layout drops the text when space runs out).")]
    public bool ShowCaption
    {
        get
        {
            return _showCaption;
        }
        set
        {
            _showCaption = value;
            ChangedPublic();
        }
    }

    [Browsable(false)]
    public abstract string DisplayValue
 { get; }

    [Browsable(false)]
    public Control? Editor => _editor;

    protected virtual int DefaultEditWidth => 110;

    public event EventHandler? ValueChanged;

    protected XRibbonEditItem()
    {
        base.Size = RibbonItemSize.Small;
    }

    protected void RaiseValueChanged()
    {
        ValueChanged?.Invoke(this, EventArgs.Empty);
    }

    internal abstract Control CreateEditor();

    internal void ChangedPublic()
    {
        ChangedInternal();
    }

    private bool ShouldSerializeEditWidth()
    {
        return _editWidth != DefaultEditWidth;
    }

    private void ResetEditWidth()
    {
        EditWidth = DefaultEditWidth;
    }

    public void FocusEditor()
    {
        _editor?.Focus();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _editor?.Dispose();
            _editor = null;
        }

        base.Dispose(disposing);
    }
}
