using System.Globalization;
using XUI.Editors;
using XUI.Forms;

namespace XUI.Scheduling;

/// <summary>
/// Outlook-style reminder window: due items, open / dismiss / dismiss all / snooze.
/// </summary>
internal sealed partial class SchedulerReminderWindow : XForm
{
    private static readonly (string Text, int Minutes)[] s_snooze = [
        ("5 minutes", 5),
        ("10 minutes", 10),
        ("15 minutes", 15),
        ("30 minutes", 30),
        ("1 hour", 60),
        ("4 hours", 240),
        ("1 day", 1440)];
    private readonly XScheduler _owner = null!;

    public SchedulerReminderWindow()
    {
        InitializeComponent();
        TitleBar.ShowIcon = false;
        foreach (var (t, _) in s_snooze)
        {
            _snooze.Items.Add(t);
        }

        _snooze.SelectedIndex = 0;
        _list.DrawItem = DrawRow;
    }

    public SchedulerReminderWindow(XScheduler owner)
        : this()
    {
        _owner = owner;
        Font = owner.Font;
        _snooze.ItemHeight = Math.Max(Font.Height, _snoozeBtn.Height - LogicalToDeviceUnits(6));
        Refill();
    }

    private void List_Changed(object? sender, EventArgs e)
    {
        Sync();
    }

    private void OpenButton_Click(object? sender, EventArgs e)
    {
        if (Selected is { } r)
        {
            _owner.ShowEditor(r.Occurrence);
        }
    }

    private void DismissButton_Click(object? sender, EventArgs e)
    {
        if (Selected is { } r)
        {
            _owner.DismissReminder(r);
        }
    }

    private void DismissAllButton_Click(object? sender, EventArgs e)
    {
        foreach (var r in _owner.ActiveReminders.ToList())
        {
            _owner.DismissReminder(r);
        }
    }

    private void SnoozeButton_Click(object? sender, EventArgs e)
    {
        if (Selected is { } r)
        {
            _owner.SnoozeReminder(r, TimeSpan.FromMinutes(s_snooze[Math.Max(0, _snooze.SelectedIndex)].Minutes));
        }
    }

    private SchedulerReminder? Selected => _list.SelectedItem?.Tag as SchedulerReminder;

    public void Refill()
    {
        var rs = _owner.ActiveReminders;
        if (rs.Count == 0)
        {
            Hide();
            return;
        }

        var keep = Selected?.Key;
        _list.Items = [.. rs.Select(r => new XItemList.Item(r.Appointment.Subject, Tag: r))];
        int i = keep == null ? 0 : Math.Max(0, rs.ToList().FindIndex(r => r.Key == keep));
        _list.SelectedIndex = Math.Min(i, rs.Count - 1);
        _header.Text = rs.Count == 1 ? "1 reminder" : $"{rs.Count} reminders";
        Sync();
        Invalidate(true);
    }

    private void Sync() => _open.Enabled = _dismiss.Enabled = _snoozeBtn.Enabled = Selected != null;

    private void DrawRow(Graphics g, XItemList.Item item, Rectangle r, Color fore)
    {
        if (item.Tag is not SchedulerReminder rem)
        {
            return;
        }

        var ci = CultureInfo.CurrentCulture;
        var now = _owner.CurrentTime;
        var o = rem.Occurrence;
        var span = o.Start - now;
        string when = o.IsLong ? o.Start.ToString("ddd d MMM", ci)
            : o.Start.ToString("ddd d MMM", ci) + ", " + o.Start.ToString("t", ci);
        string rel = span.TotalMinutes <= -1 ? $"{Human(-span)} overdue" : span.TotalMinutes < 1 ? "now" : $"in {Human(span)}";
        int pad = LogicalToDeviceUnits(10);
        using var bold = new Font(Font, FontStyle.Bold);
        var top = new Rectangle(r.Left + pad, r.Top + LogicalToDeviceUnits(4), r.Width - 2 * pad, Font.Height);
        TextRenderer.DrawText(
            g,
            rem.Appointment.Subject,
            bold,
            top,
            fore,
            TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
        TextRenderer.DrawText(
            g,
            rel,
            Font,
            top,
            span.TotalMinutes <= -1 ? Theming.ThemeManager.Current.Danger : fore,
            TextFormatFlags.Right | TextFormatFlags.SingleLine);
        var sub = new Rectangle(top.Left, top.Bottom + LogicalToDeviceUnits(2), top.Width, Font.Height);
        string loc = rem.Appointment.Location.Length > 0 ? "  ·  " + rem.Appointment.Location : "";
        TextRenderer.DrawText(
            g,
            when + loc,
            Font,
            sub,
            Theming.ThemeManager.Current.TextMuted,
            TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
    }

    internal static string Human(TimeSpan t) => t.TotalMinutes < 60
        ? $"{(int)Math.Round(t.TotalMinutes)} min"
        : t.TotalHours < 24
            ? $"{(int)t.TotalHours} h {(t.Minutes > 0 ? t.Minutes + " min" : "")}".Trim()
            : $"{(int)t.TotalDays} day{((int)t.TotalDays == 1 ? "" : "s")}";
}
