using XUI.Theming;

namespace XUI.Controls;

/// <summary>
/// Shared theme wiring for the strip subclasses.
/// </summary>
internal static class StripTheming
{
    public static void Attach(ToolStrip strip)
    {
        strip.Renderer = new XToolStripRenderer();
        Apply(strip);
        EventHandler h = (_, _) =>
        {
            if (!strip.IsDisposed)
            {
                Apply(strip);
                strip.Invalidate();
            }
        };
        ThemeManager.ThemeChanged += h;
        strip.Disposed += (_, _) => ThemeManager.ThemeChanged -= h;
        strip.ItemAdded += (_, e) =>
        {
            if (e.Item != null)
            {
                StyleItem(e.Item);
            }
        };
        if (strip is ToolStripDropDown dd)
        {
            dd.Opening += (_, _) =>
            {
                foreach (ToolStripItem i in dd.Items)
                {
                    StyleItem(i);
                }
            };
        }
    }

    public static void Apply(ToolStrip strip)
    {
        var t = ThemeManager.Current;
        strip.BackColor = strip is StatusStrip ? t.TitleBarBack : strip is ToolStripDropDown ? t.MenuBack : t.Window;
        strip.ForeColor = strip is StatusStrip ? t.TitleBarText : t.Text;
        foreach (ToolStripItem i in strip.Items)
        {
            StyleItem(i);
        }
    }

    /// <summary>
    /// Standard items with native controls inside (ToolStripTextBox / ComboBox) get the theme's input colors and a flat
    /// border, and submenus inherit the theme; the XToolStrip* hosts theme themselves.
    /// </summary>
    public static void StyleItem(ToolStripItem item)
    {
        var t = ThemeManager.Current;
        switch (item)
        {
            case ToolStripTextBox tb:
                if (tb.BorderStyle != BorderStyle.FixedSingle)
                {
                    tb.BorderStyle = BorderStyle.FixedSingle;
                }

                if (tb.BackColor != t.InputBack)
                {
                    tb.BackColor = t.InputBack;
                }

                if (tb.ForeColor != t.Text)
                {
                    tb.ForeColor = t.Text;
                }

                break;
            case ToolStripComboBox cb:
                if (cb.FlatStyle != FlatStyle.Flat)
                {
                    cb.FlatStyle = FlatStyle.Flat;
                }

                if (cb.BackColor != t.InputBack)
                {
                    cb.BackColor = t.InputBack;
                }

                if (cb.ForeColor != t.Text)
                {
                    cb.ForeColor = t.Text;
                }

                break;
            case ToolStripControlHost host when host.Control is not XControl && host.GetType().Namespace != typeof(StripTheming).Namespace:
                if (host.Control is TextBoxBase or ListControl or UpDownBase or DateTimePicker
                    && (host.Control.BackColor != t.InputBack || host.Control.ForeColor != t.Text))
                {
                    host.Control.BackColor = t.InputBack;
                    host.Control.ForeColor = t.Text;
                }

                break;
            case ToolStripDropDownItem { HasDropDownItems: true } ddi when ddi.DropDown.Renderer is not XToolStripRenderer
                && ddi.Owner?.Renderer is XToolStripRenderer r:
                ddi.DropDown.Renderer = r;
                break;
        }
    }

    /// <summary>
    /// The drop-down border settings shared by the X strips.
    /// </summary>
    public static XToolStripRenderer? RendererOf(ToolStrip s) => s.Renderer as XToolStripRenderer;
}
