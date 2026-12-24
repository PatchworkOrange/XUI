using System.ComponentModel;
using System.ComponentModel.Design;
using XUI.Controls;
using XUI.Editors;
using XUI.Forms;

namespace XUI.Design;

internal sealed partial class TitleBarItemsEditorForm : XForm
{
    private readonly XForm _target = null!;

    private readonly XFormDesignSupport _support = null!;

    private readonly IDesignerHost _host = null!;

    private List<XTitleBarItem> _items = new List<XTitleBarItem>();

    public bool Changed { get; private set; }

    private XTitleBarItem? Selected => _list.SelectedItem?.Tag as XTitleBarItem;

    internal object? GridObject => _grid.SelectedObject;

    public TitleBarItemsEditorForm()
    {
        InitializeComponent();
    }

    public TitleBarItemsEditorForm(XForm target, XFormDesignSupport support, IDesignerHost host)
        : this()
    {
        _target = target;
        _support = support;
        _host = host;
        Fill(null);
        if (_items.Count > 0)
        {
            _list.SelectedIndex = IndexOfRow(_items[0]);
        }
    }

    private void List_SelectedIndexChanged(object? sender, EventArgs e)
    {
        _grid.SelectedObject = Selected;
        UpdateButtons();
    }

    private void Grid_PropertyValueChanged(object? sender, PropertyEntryEventArgs e)
    {
        Changed = true;
        Fill(Selected);
    }

    private void AddButton_Click(object? sender, EventArgs e)
    {
        ShowAddMenu();
    }

    private void RemoveButton_Click(object? sender, EventArgs e)
    {
        RemoveSelected();
    }

    private void UpButton_Click(object? sender, EventArgs e)
    {
        MoveSelected(-1);
    }

    private void DownButton_Click(object? sender, EventArgs e)
    {
        MoveSelected(1);
    }

    private static string Describe(XTitleBarItem i)
    {
        return (i.Style == TitleBarItemStyle.Separator)
            ? "── separator ──"
            : (((i.Text.Length > 0) ? i.Text : (i.Site?.Name ?? "(item)")) + "   ·  " + i.Style.ToString().ToLowerInvariant());
    }

    private void Fill(XTitleBarItem? keep)
    {
        _items = (from i in _target.TitleBarItems
                  orderby i.Alignment, i.Order
                  select i).ToList();
        List<XItemList.Item> list = new List<XItemList.Item>();
        TitleBarItemAlignment[] array = new TitleBarItemAlignment[2]
        {
            TitleBarItemAlignment.Left,
            TitleBarItemAlignment.Right
        };
        foreach (TitleBarItemAlignment side in array)
        {
            List<XTitleBarItem> list2 = _items.Where((XTitleBarItem i) => i.Alignment == side).ToList();
            if (list2.Count != 0)
            {
                list.Add(new XItemList.Item(
                    (side == TitleBarItemAlignment.Left) ? "Left of the caption" : "Right of the caption",
                    IsHeader: true));
                list.AddRange(list2.Select((XTitleBarItem i) => new XItemList.Item(Describe(i), IsHeader: false, i)));
            }
        }

        _list.Items = list;
        if (keep != null)
        {
            _list.SelectedIndex = IndexOfRow(keep);
        }

        UpdateButtons();
    }

    private int IndexOfRow(XTitleBarItem item)
    {
        return _list.Items.FindIndex((XItemList.Item r) => r.Tag == item);
    }

    private void UpdateButtons()
    {
        XTitleBarItem? s = Selected;
        _remove.Enabled = s != null;
        List<XTitleBarItem> list = ((s == null)
            ? new List<XTitleBarItem>()
            : _items.Where((XTitleBarItem i) => i.Alignment == s.Alignment).ToList());
        _up.Enabled = s != null && list.IndexOf(s) > 0;
        _down.Enabled = s != null && list.IndexOf(s) < list.Count - 1;
    }

    private void ShowAddMenu()
    {
        XContextMenuStrip menu = new XContextMenuStrip();
        Add("Button", TitleBarItemStyle.Button);
        Add("Toggle button", TitleBarItemStyle.Toggle);
        Add("Drop-down", TitleBarItemStyle.DropDown);
        Add("Separator", TitleBarItemStyle.Separator);
        menu.Items.Add(new ToolStripSeparator());
        Add("Button on the right", TitleBarItemStyle.Button, TitleBarItemAlignment.Right);
        menu.Closed += (object? _, ToolStripDropDownClosedEventArgs _) =>
        {
            menu.BeginInvoke(menu.Dispose);
        };
        menu.Show(_add, new Point(0, _add.Height));
        void Add(string text, TitleBarItemStyle st, TitleBarItemAlignment a = TitleBarItemAlignment.Left)
        {
            menu.Items.Add(text, null, (object? _, EventArgs _) =>
            {
                XTitleBarItem? xTitleBarItem = _support.AddItem(st, a);
                if (xTitleBarItem != null)
                {
                    Changed = true;
                    Fill(xTitleBarItem);
                }
            });
        }
    }

    internal void RemoveSelected()
    {
        XTitleBarItem? selected = Selected;
        if (selected != null)
        {
            int value = _items.IndexOf(selected);
            _host.DestroyComponent(selected);
            Changed = true;
            Fill(null);
            XTitleBarItem? xTitleBarItem = ((_items.Count == 0) ? null : _items[Math.Clamp(value, 0, _items.Count - 1)]);
            if (xTitleBarItem != null)
            {
                _list.SelectedIndex = IndexOfRow(xTitleBarItem);
            }
        }
    }

    internal void MoveSelected(int delta)
    {
        XTitleBarItem? s = Selected;
        if (s == null)
        {
            return;
        }

        List<XTitleBarItem> list = _items.Where((XTitleBarItem i) => i.Alignment == s.Alignment).ToList();
        int num = list.IndexOf(s);
        int num2 = num + delta;
        if (num < 0 || num2 < 0 || num2 >= list.Count)
        {
            return;
        }

        List<XTitleBarItem> list2 = list;
        int index = num;
        int index2 = num2;
        XTitleBarItem value = list[num2];
        XTitleBarItem value2 = list[num];
        list2[index] = value;
        list[index2] = value2;
        PropertyDescriptor? propertyDescriptor = TypeDescriptor.GetProperties(typeof(XTitleBarItem))["Order"];
        for (int num3 = 0; num3 < list.Count; num3++)
        {
            if (list[num3].Order != num3)
            {
                propertyDescriptor?.SetValue(list[num3], num3);
            }
        }

        Changed = true;
        Fill(s);
    }

    internal void SelectItem(XTitleBarItem item)
    {
        _list.SelectedIndex = IndexOfRow(item);
    }
}
