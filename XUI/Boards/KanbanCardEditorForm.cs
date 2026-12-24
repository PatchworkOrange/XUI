using XUI.Charts;
using XUI.Forms;

namespace XUI.Boards;

/// <summary>
/// The board's card dialog: title, description, column, swimlane, assignee (suggesting people already on the
/// board), due date, priority, tags, color, checklist progress. OK applies everything as one undo step; Delete
/// returns Abort.
/// </summary>
public sealed partial class KanbanCardEditorForm : XForm
{
    private readonly XKanban _board;
    private readonly KanbanCard _card;

    public KanbanCardEditorForm(XKanban board, KanbanCard card)
    {
        _board = board;
        _card = card;
        InitializeComponent();
        Text = card.Title.Length > 0 ? card.Title : "Card";
        Font = board.Font;
        _error.ForeColor = ChartPalette.Critical;
        bool lanes = _board.Swimlanes.Count > 0;
        _laneLabel.Visible = lanes;
        _lane.Visible = lanes;
        _color.Items.Add("None");
        for (int i = 0; i < ChartPalette.SlotCount; i++)
        {
            _color.Items.Add($"Color {i + 1}");
        }

        Load();
    }

    private int L(int v) => LogicalToDeviceUnits(v);

    private void OkButton_Click(object? sender, EventArgs e)
    {
        if (TryApply())
        {
            DialogResult = DialogResult.OK;
            Close();
        }
    }

    private void DeleteButton_Click(object? sender, EventArgs e)
    {
        DialogResult = DialogResult.Abort;
        Close();
    }

    private void ColorComboBox_DrawItem(object? sender, DrawItemEventArgs e)
    {
        if (e.Index < 0)
        {
            return;
        }

        var b = e.Bounds;
        var theme = Theming.ThemeManager.Current;
        using (var bg = new SolidBrush((e.State & DrawItemState.Selected) != 0 ? theme.MenuHover : theme.MenuBack))
        {
            e.Graphics.FillRectangle(bg, b);
        }

        if (e.Index > 0)
        {
            using var br = new SolidBrush(ChartPalette.Series(e.Index - 1, theme.IsDark));
            e.Graphics.FillRectangle(br, b.Left + L(8), b.Top + (b.Height - L(12)) / 2, L(12), L(12));
        }

        TextRenderer.DrawText(e.Graphics, _color.Items[e.Index]?.ToString(), e.Font ?? Font,
            Rectangle.FromLTRB(
                b.Left + L(28),
                b.Top,
                b.Right,
                b.Bottom), theme.Text, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
    }

    private new void Load()
    {
        var c = _card;
        _title.Text = c.Title;
        _description.Text = c.Description.Replace("\r\n", "\n").Replace("\n", "\r\n");
        foreach (var col in _board.Columns)
        {
            _column.Items.Add(col.Title);
        }

        _column.SelectedIndex = Math.Max(0, _board.Columns.ToList().FindIndex(x => x.Key == c.ColumnKey));
        foreach (var lane in _board.Swimlanes)
        {
            _lane.Items.Add(lane.Title);
        }

        if (_board.Swimlanes.Count > 0)
        {
            _lane.SelectedIndex = Math.Max(0, _board.Swimlanes.ToList().FindIndex(x => x.Key == c.SwimlaneKey));
        }

        _assignee.Items.Add("(nobody)");
        foreach (var p in _board.Cards
            .Select(x => x.Assignee)
            .Where(a => a.Length > 0)
            .Distinct(StringComparer.CurrentCultureIgnoreCase)
            .OrderBy(a => a))
        {
            _assignee.Items.Add(p);
        }

        _assignee.SelectedIndex = Math.Max(0, _assignee.Items.IndexOf(c.Assignee));
        _due.Value = c.DueDate;
        foreach (var p in Enum.GetValues<KanbanPriority>())
        {
            _priority.Items.Add(p.ToString());
        }

        _priority.SelectedIndex = (int)c.Priority;
        _color.SelectedIndex = c.ColorSlot + 1;
        _done.Value = c.ChecklistDone;
        _total.Value = c.ChecklistTotal;
        _tags.Tokens = c.Tags;
    }

    internal bool TryApply()
    {
        _error.Text = "";
        if (_title.Text.Trim().Length == 0)
        {
            _error.Text = "Give the card a title.";
            _title.Focus();
            return false;
        }

        if (_done.Value > _total.Value)
        {
            _error.Text = "More checklist items done than there are.";
            return false;
        }

        string col = _board.Columns.Count > 0 ? _board.Columns[Math.Max(0, _column.SelectedIndex)].Key : _card.ColumnKey;
        string lane = _board.Swimlanes.Count > 0 ? _board.Swimlanes[Math.Max(0, _lane.SelectedIndex)].Key : _card.SwimlaneKey;
        _board.EditCard(_card, c =>
        {
            c.Title = _title.Text.Trim();
            c.Description = _description.Text.Trim();
            c.Assignee = _assignee.SelectedIndex > 0 ? _assignee.Text : "";
            c.DueDate = _due.Value;
            c.Priority = (KanbanPriority)Math.Max(0, _priority.SelectedIndex);
            c.ColorSlot = _color.SelectedIndex - 1;
            c.ChecklistTotal = (int)_total.Value;
            c.ChecklistDone = (int)_done.Value;
            c.Tags = _tags.Tokens;
            if (c.ColumnKey != col || c.SwimlaneKey != lane)
            {
                _board.MoveCards([c], col, lane, int.MaxValue / 2);
            }
        }, "Edit " + _title.Text.Trim());
        return true;
    }

    /// <summary>
    /// Lets the tests and apps add a person to the assignee list.
    /// </summary>
    internal void AddAssignee(string name)
    {
        if (!_assignee.Items.Contains(name))
        {
            _assignee.Items.Add(name);
        }

        _assignee.SelectedItem = name;
    }
}
