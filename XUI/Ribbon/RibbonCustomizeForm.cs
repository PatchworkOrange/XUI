using XUI.Controls;
using XUI.Forms;
using XUI.Spreadsheet;

namespace XUI.Ribbon;

internal sealed partial class RibbonCustomizeForm : XForm
{
    private readonly XRibbon _ribbon = null!;

    private readonly string _before = "";

    internal CheckOutline TabsList => _tabs;

    internal CheckOutline CommandsList => _commands;

    public RibbonCustomizeForm()
    {
        InitializeComponent();
    }

    public RibbonCustomizeForm(XRibbon ribbon)
        : this()
    {
        _ribbon = ribbon;
        _before = ribbon.SaveLayout();
        ribbon.ResetLayoutCapture();
        Font = ribbon.Font;
        LoadTabs();
        LoadCommands();
    }

    private void Tabs_CheckChanged(object? sender, int i)
    {
        object? tag = _tabs.Rows[i].Tag;
        if (tag is XRibbonPage xRibbonPage)
        {
            xRibbonPage.Visible = _tabs.Rows[i].Checked;
        }
        else if (tag is XRibbonGroup xRibbonGroup)
        {
            xRibbonGroup.Visible = _tabs.Rows[i].Checked;
        }
    }

    private void Tabs_SelectionChanged(object? sender, EventArgs e)
    {
        SyncButtons();
    }

    private void Tabs_RowDoubleClick(object? sender, EventArgs e)
    {
        Rename();
    }

    private void Commands_CheckChanged(object? sender, int i)
    {
        if (_commands.Rows[i].Tag is XRibbonItem item)
        {
            item.ShowInQuickAccessToolbar = _commands.Rows[i].Checked;
        }
    }

    private void Filter_TextChanged(object? sender, EventArgs e)
    {
        if (_ribbon != null)
        {
            LoadCommands();
        }
    }

    private void UpButton_Click(object? sender, EventArgs e)
    {
        MoveSelected(-1);
    }

    private void DownButton_Click(object? sender, EventArgs e)
    {
        MoveSelected(1);
    }

    private void RenameButton_Click(object? sender, EventArgs e)
    {
        Rename();
    }

    private void ResetButton_Click(object? sender, EventArgs e)
    {
        _ribbon.ResetLayout();
        LoadTabs();
        LoadCommands();
    }

    private void RibbonCustomizeForm_FormClosed(object? sender, FormClosedEventArgs e)
    {
        if (DialogResult != DialogResult.OK && _ribbon != null)
        {
            _ribbon.RestoreLayout(_before);
        }
    }

    private void LoadTabs(object? select = null)
    {
        List<CheckOutline.Row> list = new List<CheckOutline.Row>();
        foreach (XRibbonPage page in _ribbon.Pages)
        {
            list.Add(new CheckOutline.Row(page, 0, page.Text, null, page.Visible));
            foreach (XRibbonGroup group in page.Groups)
            {
                list.Add(new CheckOutline.Row(group, 1, group.Text, XRibbon.GroupImage(group, LogicalToDeviceUnits(16)), group.Visible));
            }
        }

        _tabs.SetRows(list);
        if (select != null)
        {
            _tabs.SelectedIndex = list.FindIndex((CheckOutline.Row r) => r.Tag == select);
        }

        SyncButtons();
    }

    private void LoadCommands()
    {
        string q = _filter.Text.Trim();
        IOrderedEnumerable<XRibbonItem> source = (from i in _ribbon.Pages
            .SelectMany((XRibbonPage p) => p.Groups)
            .SelectMany((XRibbonGroup g) => g.Items)
                                                  where i.Style != RibbonItemStyle.Separator
                                                      && !(i is XRibbonEditItem)
                                                      && i.Text.Length > 0
                                                      && (q.Length == 0 || i.Text.Contains(q, StringComparison.CurrentCultureIgnoreCase))
                                                  group i by i.Text into g
                                                  select g.First()).OrderBy(
                                                      (XRibbonItem i) => i.Text,
                                                      StringComparer.CurrentCultureIgnoreCase);
        _commands.SetRows(source
            .Select((XRibbonItem i) => new CheckOutline.Row(
                i,
                0,
                i.Text,
                i.SmallIcon(LogicalToDeviceUnits(16)),
                i.ShowInQuickAccessToolbar))
            .ToList());
    }

    private void SyncButtons()
    {
        object? selected = _tabs.SelectedRow?.Tag;
        var (index, count) = selected switch
        {
            XRibbonPage page => (_ribbon.Pages.IndexOf(page), _ribbon.Pages.Count),
            XRibbonGroup { Page: { } parent } group => (parent.Groups.IndexOf(group), parent.Groups.Count),
            _ => (-1, 0)
        };
        _up.Enabled = index > 0;
        _down.Enabled = index >= 0 && index + 1 < count;
        _rename.Enabled = index >= 0;
    }

    internal void MoveSelected(int delta)
    {
        switch (_tabs.SelectedRow?.Tag)
        {
            case XRibbonPage page:
                _ribbon.Pages.Move(page, _ribbon.Pages.IndexOf(page) + delta);
                LoadTabs(page);
                break;
            case XRibbonGroup { Page: { } parent } group:
                parent.Groups.Move(group, parent.Groups.IndexOf(group) + delta);
                LoadTabs(group);
                break;
        }
    }

    private void Rename()
    {
        object? obj = _tabs.SelectedRow?.Tag;
        string text;
        if (obj is XRibbonPage xRibbonPage)
        {
            text = xRibbonPage.Text;
        }
        else
        {
            text = ((!(obj is XRibbonGroup xRibbonGroup)) ? "" : xRibbonGroup.Text);
        }

        string initial = text;
        if (obj == null)
        {
            return;
        }

        string? text2 = PromptForm.Ask(this, "Rename", (obj is XRibbonPage) ? "Tab name" : "Group name", initial, multiline: false, Font);
        if (!string.IsNullOrWhiteSpace(text2))
        {
            if (obj is XRibbonPage xRibbonPage2)
            {
                xRibbonPage2.Text = text2.Trim();
            }
            else
            {
                ((XRibbonGroup)obj).Text = text2.Trim();
            }

            LoadTabs(obj);
        }
    }
}
