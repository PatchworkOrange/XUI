using System.Runtime.CompilerServices;
using XUI.Forms;

namespace XUI.Controls;

/// <summary>
/// A torn-off menu: a small owned tool window that mirrors the menu's items live.
/// </summary>
public sealed partial class XTearOffWindow : XForm
{
    private readonly TearOffPanel _panel;

    internal XTearOffWindow(ToolStripDropDown source)
    {
        Source = source;
        Text = TearOffMenus.TitleOf(source);
        ShowInTaskbar = false;
        MinimizeBox = MaximizeBox = false;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        StartPosition = FormStartPosition.Manual;
        KeyPreview = true;
        TitleBar.ShowIcon = false;
        TitleBar.Height = 30;
        Font = source.Font;
        _panel = new TearOffPanel(this) { Dock = DockStyle.Fill };
        Controls.Add(_panel);
        FitToItems();
        source.Disposed += (_, _) =>
        {
            if (!IsDisposed)
            {
                Close();
            }
        };
        Application.Idle += OnIdle;
    }

    /// <summary>
    /// The drop-down this window mirrors.
    /// </summary>
    public ToolStripDropDown Source
 { get; }

    /// <summary>
    /// The items shown (the source's available items, without the tear strip).
    /// </summary>
    public IReadOnlyList<ToolStripItem> Items => [.. Source.Items
        .Cast<ToolStripItem>()
        .Where(i => i is not TearOffMenus.TearOffStripItem && i.Available)];

    /// <summary>
    /// Clicks the item at <paramref name="index"/> as if the user had (opens its submenu when it has one).
    /// </summary>
    public void ActivateItem(int index) => _panel.Activate(index);

    internal void FitToItems()
    {
        var size = _panel.MeasureContent();
        SetDialogContentSize(size);
    }

    private void OnIdle(object? sender, EventArgs e)
    {
        // mirror changes made elsewhere (check marks toggled by code, items enabled, added or renamed)
        if (IsDisposed)
        {
            return;
        }

        if (_panel.SignatureChanged())
        {
            FitToItems();
            _panel.Invalidate();
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.Escape)
        {
            Close();
            e.Handled = true;
        }
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        Application.Idle -= OnIdle;
        base.OnFormClosed(e);
    }
}
