using System.Globalization;
using XUI.Charts;
using XUI.Controls;
using XUI.Editors;
using XUI.Forms;

namespace XUI.Scheduling;

/// <summary>
/// The Gantt chart's task dialog: name, start, duration, % complete, live finish, manual scheduling, bar color,
/// predecessors (task, link type and lag per row), resources and notes. OK applies everything as one undo step.
/// </summary>
public sealed partial class GanttTaskEditorForm : XForm
{
    private readonly XGantt _owner = null!;
    private readonly GanttTask _task = null!;
    private readonly List<(XComboBox Task, XComboBox Type, XNumericUpDown Lag, XButton Remove)> _rows = [];
    private readonly List<GanttTask> _candidates = [];

    public GanttTaskEditorForm()
    {
        InitializeComponent();
    }

    public GanttTaskEditorForm(XGantt owner, GanttTask task)
        : this()
    {
        _owner = owner;
        _task = task;
        _candidates = owner.AllTasks.Where(t => t != task && !t.IsSummary && !task.IsAncestorOf(t)).ToList();
        Text = task.Name.Length > 0 ? task.Name : "Task";
        Font = owner.Font;
        _predecessorsLabel.Font = new Font(Font, FontStyle.Bold);
        _error.ForeColor = ChartPalette.Critical;
        _color.Items.Add("Default");
        for (int i = 0; i < ChartPalette.SlotCount; i++)
        {
            _color.Items.Add($"Color {i + 1}");
        }

        _calendar.Items.Add("Standard");
        foreach (var c in _owner.Calendars)
        {
            _calendar.Items.Add(c.Name.Length > 0 ? c.Name : "Calendar");
        }

        LoadValues();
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

    private void ColorComboBox_DrawItem(object? sender, DrawItemEventArgs e)
    {
        e.DrawBackground();
        if (e.Index < 0)
        {
            return;
        }

        var b = e.Bounds;
        using (var br = new SolidBrush(ChartPalette.Series(Math.Max(0, e.Index - 1), Theming.ThemeManager.Current.IsDark)))
        {
            e.Graphics.FillRectangle(br, b.Left + L(6), b.Top + (b.Height - L(12)) / 2, L(12), L(12));
        }

        TextRenderer.DrawText(e.Graphics, _color.Items[e.Index]?.ToString(), e.Font ?? Font,
            Rectangle.FromLTRB(
                b.Left + L(24),
                b.Top,
                b.Right,
                b.Bottom), e.ForeColor, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
    }

    private void AddLinkButton_Click(object? sender, EventArgs e)
    {
        AddLinkRow(null, GanttLinkType.FinishToStart, 0);
    }

    private void Schedule_Changed(object? sender, EventArgs e)
    {
        if (_owner != null)
        {
            UpdateFinish();
        }
    }

    private void AddLinkRow(GanttTask? pred, GanttLinkType type, int lag)
    {
        int rowH = L(32);
        int y = _rows.Count * (rowH + L(6)) - _links.VerticalScroll.Value;
        var task = new XComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        foreach (var c in _candidates)
        {
            task.Items.Add($"{c.Id}  {c.Name}");
        }

        if (pred != null)
        {
            task.SelectedIndex = _candidates.IndexOf(pred);
        }

        var kind = new XComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        foreach (var t in Enum.GetValues<GanttLinkType>())
        {
            kind.Items.Add(GanttDependency.Describe(t));
        }

        kind.SelectedIndex = (int)type;
        var lagBox = new XNumericUpDown
        {
            Minimum = -999,
            Maximum = 999,
            Value = lag,
            Suffix = " d lag"
        };
        var remove = new XButton
        {
            Text = "Remove",
            Style = ButtonStyle.Subtle
        };
        int w = _links.ClientSize.Width - L(4);
        task.SetBounds(0, y, w - L(392), rowH);
        kind.SetBounds(w - L(384), y, L(150), rowH);
        lagBox.SetBounds(w - L(226), y, L(136), rowH);
        remove.SetBounds(w - L(84), y, L(84), rowH);
        var row = (task, kind, lagBox, remove);
        remove.Click += (_, _) =>
        {
            _rows.Remove(row);
            _links.Controls.Remove(task);
            _links.Controls.Remove(kind);
            _links.Controls.Remove(lagBox);
            _links.Controls.Remove(remove);
            task.Dispose();
            kind.Dispose();
            lagBox.Dispose();
            remove.Dispose();
            RelayoutLinks();
        };
        _rows.Add(row);
        _links.Controls.AddRange([task, kind, lagBox, remove]);
        if (pred == null)
        {
            task.Focus();
        }
    }

    private void RelayoutLinks()
    {
        int rowH = L(32);
        for (int i = 0; i < _rows.Count; i++)
        {
            int y = i * (rowH + L(6)) - _links.VerticalScroll.Value;
            _rows[i].Task.Top = _rows[i].Type.Top = _rows[i].Lag.Top = _rows[i].Remove.Top = y;
        }
    }

    private void LoadValues()
    {
        var t = _task;
        _name.Text = t.Name;
        _start.Value = t.Start;
        _duration.Value = t.Duration;
        _progress.Value = t.Progress;
        _manual.Checked = t.Manual;
        _color.SelectedIndex = t.ColorSlot + 1;
        _notes.Text = t.Notes;
        _resources.Tokens = t.Resources.Select(r => t.GetUnits(r) == 100 ? r.Name : $"{r.Name} [{t.GetUnits(r)}%]").ToArray();
        _calendar.SelectedIndex = t.Calendar == null ? 0 : Math.Max(0, _owner.Calendars.IndexOf(t.Calendar) + 1);
        _effort.Checked = t.EffortDriven;
        foreach (var d in _owner.Dependencies.Where(d => d.Successor == t).OrderBy(d => d.Predecessor.Id))
        {
            AddLinkRow(d.Predecessor, d.Type, d.Lag);
        }

        bool summary = t.IsSummary;
        _start.Enabled = _duration.Enabled = _progress.Enabled = _manual.Enabled = _addLink.Enabled = _links.Enabled = _calendar.Enabled = _effort.Enabled = !summary;
        if (summary)
        {
            _finish.Text = "Dates come from the subtasks";
        }
        else
        {
            UpdateFinish();
        }
    }

    private void UpdateFinish()
    {
        if (_task.IsSummary)
        {
            return;
        }

        var s = _start.Value ?? _task.Start;
        int d = (int)_duration.Value;
        var ci = CultureInfo.CurrentCulture;
        var cal = SelectedCalendar ?? _owner.Calendar;
        _finish.Text = d == 0
            ? "Milestone"
            : "Finish " + cal.EndOf(s, d + _task.SplitDays).AddDays(-1).ToString("ddd d MMM yyyy", ci) + (_task.IsSplit ? " (split)" : "");
    }

    /// <summary>
    /// Checks the predecessor rows; returns the links to keep or null with an error shown.
    /// </summary>
    private List<(GanttTask Pred, GanttLinkType Type, int Lag)>? ReadLinks()
    {
        var list = new List<(GanttTask, GanttLinkType, int)>();
        var others = _owner.Dependencies.Where(d => d.Successor != _task).ToList();
        foreach (var r in _rows)
        {
            if (r.Task.SelectedIndex < 0)
            {
                continue;
            }

            var p = _candidates[r.Task.SelectedIndex];
            if (list.Any(x => x.Item1 == p))
            {
                _error.Text = $"{p.Name} is listed twice.";
                return null;
            }

            if (GanttEngine.WouldCycle(others, p, _task))
            {
                _error.Text = $"Linking {p.Name} would make a loop.";
                return null;
            }

            list.Add((p, (GanttLinkType)Math.Max(0, r.Type.SelectedIndex), (int)r.Lag.Value));
        }

        return list;
    }

    private GanttCalendar? SelectedCalendar => _calendar.SelectedIndex > 0 && _calendar.SelectedIndex - 1 < _owner.Calendars.Count
        ? _owner.Calendars[_calendar.SelectedIndex - 1]
        : null;

    /// <summary>
    /// Validates and applies the dialog to the task (internal for tests).
    /// </summary>
    internal bool TryApply()
    {
        _error.Text = "";
        if (_name.Text.Trim().Length == 0)
        {
            _error.Text = "Give the task a name.";
            _name.Focus();
            return false;
        }

        var links = _task.IsSummary ? [] : ReadLinks();
        if (links == null)
        {
            return false;
        }

        foreach (var tok in _resources.Tokens)
        {
            if (!XGantt.TryParseAssignment(tok, out _, out _))
            {
                _error.Text = $"\"{tok}\": type a name, optionally with units such as \"Kelly [50%]\".";
                return false;
            }
        }

        _owner.ApplyTaskEditor(_task, _name.Text.Trim(), _notes.Text, _start.Value ?? _task.Start, (int)_duration.Value, (int)_progress.Value,
            _manual.Checked, _color.SelectedIndex - 1, links, _resources.Tokens, SelectedCalendar, _effort.Checked);
        return true;
    }
}
