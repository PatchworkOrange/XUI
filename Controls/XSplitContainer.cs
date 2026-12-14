using System.ComponentModel;
using XUI.Theming;

namespace XUI.Controls;

/// <summary>
/// Themed <see cref="SplitContainer"/>: the splitter takes its color from the theme border
/// (or <see cref="SplitterColor"/>), and follows theme changes. All layout behaviour
/// (splitter dragging, panels, FixedPanel) is the stock SplitContainer's.
/// </summary>
[ToolboxItem(true)]
// No [Designer] on purpose: SplitContainerDesigner is internal to WinForms, so the stock
// split designer (splitter dragging in the designer) is inherited from SplitContainer.
[Description("Split container with a themed splitter.")]
public class XSplitContainer : SplitContainer
{
    private Color _splitterColor = Color.Empty;

    public XSplitContainer()
    {
        DoubleBuffered = true;
        BackColor = ResolveSplitterColor();
        ThemeManager.ThemeChanged += OnThemeChanged;
    }

    [Category("Appearance")]
    [Description("Splitter color. Empty uses the theme border.")]
    public Color SplitterColor
    {
        get => _splitterColor;
        set
        {
            _splitterColor = value;
            BackColor = ResolveSplitterColor();
            Invalidate();
        }
    }

    private bool ShouldSerializeSplitterColor() => !_splitterColor.IsEmpty;
    private void ResetSplitterColor() => SplitterColor = Color.Empty;

    private Color ResolveSplitterColor()
    {
        if (!_splitterColor.IsEmpty)
        {
            return _splitterColor;
        }

        var b = ThemeManager.Current.Border;
        return b.IsEmpty ? Color.Gray : b;
    }

    private void OnThemeChanged(object? sender, EventArgs e)
    {
        if (!IsDisposed && _splitterColor.IsEmpty)
        {
            BackColor = ResolveSplitterColor();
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
}
