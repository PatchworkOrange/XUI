using XUI.Forms;
using static XUI.Native.NativeMethods;

namespace XUI.Docking;

/// <summary>
/// Floating window. Tool windows: one pane, or several as tabs along the bottom. Document windows (documents that
/// were floated): a top-level window of its own (taskbar, minimize, maximize) with a document tab strip on top that
/// other documents can be dropped into, like Visual Studio's floating document "rafts".
/// </summary>
internal sealed class DockFloatForm : XForm
{
    private readonly XDockPanel _panel;
    private readonly DockFloatTabStrip _strip;
    private bool _closingByPanel;
    private readonly List<XDockPane> _panes = [];

    public Panel Host { get; } = new() { Dock = DockStyle.Fill };
    public IReadOnlyList<XDockPane> Panes => _panes;

    public XDockPane? ActivePane
 { get; private set; }

    public bool IsDocumentWindow
 { get; }

    public DockFloatForm(XDockPanel panel, bool documents = false)
    {
        _panel = panel;
        IsDocumentWindow = documents;
        StartPosition = FormStartPosition.Manual;
        KeyPreview = true;
        if (documents)
        {
            FormBorderStyle = FormBorderStyle.Sizable;
            MinimizeBox = MaximizeBox = true;
            ShowInTaskbar = true;
            ShowIcon = false;
            TitleBar.Height = 34;
        }
        else
        {
            FormBorderStyle = FormBorderStyle.SizableToolWindow;
            MinimizeBox = MaximizeBox = false;
            ShowInTaskbar = false;
            ShowIcon = false;
            TitleBar.Height = 30;
            TitleBar.DoubleClickMaximize = false;
        }

        _strip = new DockFloatTabStrip(this)
        {
            Dock = documents ? DockStyle.Top : DockStyle.Bottom,
            Visible = documents
        };
        Controls.Add(Host);
        Controls.Add(_strip);
    }

    /// <summary>
    /// Re-sorts the tabs (pinned first, then DockOrder).
    /// </summary>
    public void Resort()
    {
        var sorted = _panes.OrderBy(p => p.IsPinned ? 0 : 1).ThenBy(p => p.DockOrder).ToList();
        _panes.Clear();
        _panes.AddRange(sorted);
        Sync();
    }

    internal XDockPanel Panel => _panel;

    public void AddPane(XDockPane pane)
    {
        if (_panes.Contains(pane))
        {
            return;
        }

        int i = _panes.FindIndex(p => (p.IsPinned ? 0 : 1, p.DockOrder).CompareTo((pane.IsPinned ? 0 : 1, pane.DockOrder)) > 0);
        if (i < 0)
        {
            _panes.Add(pane);
        }
        else
        {
            _panes.Insert(i, pane);
        }

        pane.Dock = DockStyle.Fill;
        pane.TextChanged += Pane_TextChanged;
        SelectPane(pane);
    }

    public void RemovePane(XDockPane pane)
    {
        int i = _panes.IndexOf(pane);
        if (i < 0)
        {
            return;
        }

        _panes.RemoveAt(i);
        pane.TextChanged -= Pane_TextChanged;
        if (ActivePane == pane)
        {
            ActivePane = null;
            if (_panes.Count > 0)
            {
                SelectPane(_panes[Math.Min(i, _panes.Count - 1)]);
            }
        }
        else
        {
            Sync();
        }
    }

    public void SelectPane(XDockPane pane)
    {
        if (!_panes.Contains(pane))
        {
            return;
        }

        ActivePane = pane;
        Sync();
    }

    private void Pane_TextChanged(object? sender, EventArgs e) => Sync();

    private void Sync()
    {
        foreach (var p in _panes)
        {
            p.Visible = p == ActivePane;
        }

        ActivePane?.BringToFront();
        Text = ActivePane == null
            ? ""
            : IsDocumentWindow && _panes.Count > 1 ? $"{ActivePane.Text} (+{_panes.Count - 1})" : ActivePane.Text;
        _strip.Height = (int)Math.Round((IsDocumentWindow ? 34 : 26) * DeviceDpi / 96f);
        _strip.Visible = IsDocumentWindow || _panes.Count > 1;
        _strip.Invalidate();
    }

    protected override void WndProc(ref Message m)
    {
        switch (m.Msg)
        {
            case WM_NCLBUTTONDBLCLK when (int)m.WParam == HTCAPTION && !IsDocumentWindow: // document windows maximize like any window
                var all = _panes.ToList();
                _panel.BeginInvoke(() =>
                {
                    foreach (var p in all)
                    {
                        _panel.ToggleFloat(p);
                    }
                });
                return;
            case WM_MOVING:
                _panel.OnFloatMoving(this);
                break;
            case WM_EXITSIZEMOVE:
                _panel.OnFloatMoveEnd(this);
                break;
        }

        base.WndProc(ref m);
    }

    private void SaveBounds()
    {
        if (WindowState == FormWindowState.Normal && IsHandleCreated)
        {
            foreach (var p in _panes)
            {
                p.FloatBounds = Bounds;
            }
        }
    }

    protected override void OnMove(EventArgs e)
    {
        base.OnMove(e);
        SaveBounds();
    }

    protected override void OnResizeEnd(EventArgs e)
    {
        base.OnResizeEnd(e);
        SaveBounds();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        if (_closingByPanel || e.CloseReason != CloseReason.UserClosing)
        {
            return;
        }

        e.Cancel = true;
        var all = _panes.ToList(); // the window's X closes every tab in it
        _panel.BeginInvoke(() =>
        {
            foreach (var p in all)
            {
                _panel.ClosePane(p);
            }
        });
    }

    public void CloseByPanel()
    {
        _closingByPanel = true;
        Close();
        Dispose();
    }
}
