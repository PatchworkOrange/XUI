using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Drawing.Design;
using System.Windows.Forms.Design;
using XUI.Editors;

namespace XUI.Controls;

/// <summary>
/// Base of the themed controls that sit in menus, tool bars, status bars and context menus. Each one hosts a real
/// XUI control (so it follows the theme like the rest of the form) and is offered in the Visual Studio strip
/// designer's "Add item" drop-down. Sizes are at 96 DPI and scale with the strip.
/// </summary>
[ToolboxItem(false), DesignerCategory("Code")]
public abstract class XToolStripHost<T> : ToolStripControlHost where T : Control, new()
{
    protected XToolStripHost() : base(new T())
    {
        AutoSize = false;
        Size = DefaultSize;
        Theming.ThemeManager.ThemeChanged += OnThemeChanged;
    }

    private void OnThemeChanged(object? sender, EventArgs e)
    {
        if (!IsDisposed)
        {
            ApplyTheme();
        }
    }

    protected override void OnOwnerChanged(EventArgs e)
    {
        base.OnOwnerChanged(e);
        ApplyTheme();
    }

    protected override void OnParentChanged(ToolStrip? oldParent, ToolStrip? newParent)
    {
        base.OnParentChanged(oldParent, newParent);
        ApplyTheme();
    }

    /// <summary>
    /// The host copies the item's colors into the control, and a strip's defaults are the system colors (black text);
    /// give the control the theme's text color for where it sits (title-bar text on a status bar) and the strip's back.
    /// </summary>
    private int _scaledDpi = 96;

    /// <summary>
    /// Sizes are given at 96 DPI; scale them once for the strip's DPI (menus, status bars on 150% screens…).
    /// </summary>
    private void ScaleForDpi(ToolStrip strip)
    {
        int dpi = strip.DeviceDpi;
        if (dpi == _scaledDpi || dpi <= 0)
        {
            return;
        }

        float f = (float)dpi / _scaledDpi;
        _scaledDpi = dpi;
        Size = new Size((int)Math.Round(Width * f), (int)Math.Round(Height * f));
    }

    protected virtual void ApplyTheme()
    {
        var t = Theming.ThemeManager.Current;
        var strip = Parent ?? Owner;
        if (strip != null)
        {
            ScaleForDpi(strip);
        }

        var fore = strip is StatusStrip ? t.TitleBarText : t.Text;
        if (ForeColor != fore)
        {
            ForeColor = fore;
        }

        var back = strip is StatusStrip ? t.TitleBarBack : strip is ToolStripDropDown ? t.MenuBack : strip?.BackColor ?? t.Window;
        // inputs and buttons keep their own fill (the theme's input / button colors); the rest sit on the strip
        if (HostedControl is not (XComboBox or XTextBox or XEditBase or XButton) && BackColor != back)
        {
            BackColor = back;
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Theming.ThemeManager.ThemeChanged -= OnThemeChanged;
        }

        base.Dispose(disposing);
    }

    /// <summary>
    /// The hosted XUI control (for anything the item doesn't expose itself).
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public T HostedControl => (T)Control;

    protected override Size DefaultSize => new(150, 26);
    protected override Padding DefaultMargin => new(2, 1, 2, 1);

    // smart tag beside the framework's strip item designer (which provides the in-place editing in the strip)
    private Design.ExtraSmartTag? _extraTag;

    public override ISite? Site
    {
        get => base.Site;
        set
        {
            base.Site = value;
            _extraTag = Design.ExtraSmartTag.UpdatePropertiesOnly(_extraTag, this, value, SmartTagProperties);
        }
    }

    /// <summary>
    /// Properties shown on the item's smart tag.
    /// </summary>
    protected virtual string[] SmartTagProperties => ["Width"];
}
