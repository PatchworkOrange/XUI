using System.ComponentModel;
using XUI.Controls;

namespace XUI.Docking;

public partial class XDockPanel
{
    private readonly List<XDockPane> _mru = [];
    private bool _useSwitcher = true;

    /// <summary>
    /// Ctrl+Tab shows the window switcher (tool windows + files, most recent first). False = plain document cycling.
    /// </summary>
    [Category("Behavior"), DefaultValue(true)]
    public bool UseWindowSwitcher
    {
        get => _useSwitcher;
        set => _useSwitcher = value;
    }

    /// <summary>
    /// Panes in most-recently-activated order.
    /// </summary>
    [Browsable(false)]
    public IReadOnlyList<XDockPane> RecentPanes => _mru.Where(p => _panes.Contains(p) && p.DockState != DockState.Hidden).ToList();

    private void Touch(XDockPane pane)
    {
        _mru.Remove(pane);
        _mru.Insert(0, pane);
    }

    /// <summary>
    /// Shows the Ctrl+Tab switcher. While Ctrl is held, Tab / Shift+Tab / arrows move; releasing Ctrl switches.
    /// </summary>
    public void ShowWindowSwitcher(bool reverse = false)
    {
        var items = RecentPanes.ToList();
        foreach (var p in _panes.Where(p => p.DockState != DockState.Hidden && !items.Contains(p)))
        {
            items.Add(p);
        }

        if (items.Count == 0)
        {
            return;
        }

        var sw = new DockWindowSwitcher(this, items, reverse);
        sw.Show(FindForm());
    }

    internal void ShowPaneMenu(XDockPane pane, Point at) => ShowPaneMenu(pane, this, at);

    /// <summary>
    /// The tab / caption context menu (also used by floating windows' tab strips).
    /// </summary>
    internal void ShowPaneMenu(XDockPane pane, Control target, Point at)
    {
        var menu = new XContextMenuStrip();
        void Add(
            string text,
            Action a,
            bool enabled = true) => menu.Items.Add(new ToolStripMenuItem(text, null, (_, _) => a()) { Enabled = enabled });
        if (pane.DockState == DockState.Float)
        {
            bool shared = FloatMates(pane).Count > 1;
            if (pane.IsFloatingDocument)
            {
                Add("Close", () => ClosePane(pane), pane.AllowClose);
                Add("Close All But Pinned", CloseAllButPinned, AllDocuments.Any(d => !d.IsPinned));
                Add(pane.IsPinned ? "Unpin Tab" : "Pin Tab", () => pane.IsPinned = !pane.IsPinned);
                menu.Items.Add(new ToolStripSeparator());
                Add("Dock as Tabbed Document", () => ToggleFloat(pane));
                Add("Dock All in This Window", () =>
                {
                    foreach (var p in FloatMates(pane).ToList())
                    {
                        ToggleFloat(p);
                    }
                });
                Add("Move to New Window", () => MoveToNewFloatingWindow(pane), shared);
            }
            else
            {
                Add("Dock", () => ToggleFloat(pane));
                Add("Move to New Window", () => MoveToNewFloatingWindow(pane), shared);
                menu.Items.Add(new ToolStripSeparator());
                Add("Close", () => ClosePane(pane), pane.AllowClose);
            }
        }
        else if (pane.IsDocument)
        {
            int groups = DocumentGroupCount;
            var docGroups = _panes.Where(p => p.IsDocument).Select(p => p.DockGroup).Distinct().OrderBy(g => g).ToList();
            int index = docGroups.IndexOf(pane.DockGroup);
            bool alone = _panes.Count(p => p.IsDocument && p.DockGroup == pane.DockGroup) == 1;
            Add("Close", () => ClosePane(pane), pane.AllowClose);
            Add("Close All But This", () => CloseAllDocuments(pane), AllDocuments.Count() > 1);
            Add("Close All But Pinned", CloseAllButPinned, AllDocuments.Any(d => !d.IsPinned) && AllDocuments.Any(d => d.IsPinned));
            Add("Close All Documents", () => CloseAllDocuments());
            menu.Items.Add(new ToolStripSeparator());
            Add(pane.IsPinned ? "Unpin Tab" : "Pin Tab", () => pane.IsPinned = !pane.IsPinned);
            Add("Show Pinned Tabs in a Separate Row", () => PinnedTabsInSeparateRow = !PinnedTabsInSeparateRow);
            ((ToolStripMenuItem)menu.Items[^1]).Checked = _pinnedRow;
            menu.Items.Add(new ToolStripSeparator());
            Add(
                "New Vertical Tab Group",
                () => NewDocumentGroup(pane, Orientation.Horizontal),
                !alone && (groups <= 1 || _docSplit == Orientation.Horizontal));
            Add(
                "New Horizontal Tab Group",
                () => NewDocumentGroup(pane, Orientation.Vertical),
                !alone && (groups <= 1 || _docSplit == Orientation.Vertical));
            Add("Move to Previous Tab Group", () => MoveToDocumentGroup(pane, -1), index > 0);
            Add("Move to Next Tab Group", () => MoveToDocumentGroup(pane, +1), index < groups - 1);
            menu.Items.Add(new ToolStripSeparator());
            Add("Float", () => ToggleFloat(pane), pane.AllowFloat);
        }
        else
        {
            Add("Float", () => ToggleFloat(pane), pane.AllowFloat);
            Add("Auto Hide", () => ToggleAutoHide(pane), pane.AllowAutoHide);
            Add("Dock as Tabbed Document", () =>
            {
                pane.DockGroup = _docGroup?.No ?? 0;
                pane.DockOrder = NextOrder(DockState.Document, pane.DockGroup);
                pane.DockState = DockState.Document;
                ActivatePane(pane);
            });
            menu.Items.Add(new ToolStripSeparator());
            Add("Close", () => ClosePane(pane), pane.AllowClose);
        }

        menu.Closed += (_, _) => BeginInvoke(menu.Dispose);
        menu.Show(target, at);
    }
}
