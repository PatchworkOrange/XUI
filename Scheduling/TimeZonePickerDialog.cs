using System.ComponentModel;
using System.Drawing.Design;
using System.Globalization;
using System.Windows.Forms.Design;
using XUI.Forms;
using XUI.Navigation;

namespace XUI.Scheduling;

/// <summary>
/// Picks one or several time zones: a search box over every zone on this computer, with its current time and UTC
/// offset. Used by the scheduler's time zone properties in Visual Studio and available to apps.
/// </summary>
[ToolboxItem(false)]
public sealed partial class TimeZonePickerDialog : XForm
{
    private readonly bool _multi;
    private readonly HashSet<string> _checked = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> _captions = new(StringComparer.OrdinalIgnoreCase);
    private string _single = "";

    public TimeZonePickerDialog()
    {
        InitializeComponent();
        _list.Columns.Add("Time zone", "", 380);
        _list.Columns.Add("Now", "", 90);
        _list.Columns.Add("Offset", "", 80);
    }

    /// <param name="multiSelect">Check several zones (AdditionalTimeZones) instead of picking one.</param>
    /// <param name="value">One id, or a ';'-separated list ("id|caption" entries keep their caption).</param>
    public TimeZonePickerDialog(bool multiSelect, string? value)
        : this()
    {
        _multi = multiSelect;
        Text = multiSelect ? "Additional time zones" : "Time zone";
        if (multiSelect)
        {
            foreach (var raw in (value ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                var p = raw.Split('|', 2, StringSplitOptions.TrimEntries);
                if (SchedulerTimeZones.Find(p[0]) is not { } z)
                {
                    continue;
                }

                _checked.Add(z.Id);
                if (p.Length > 1)
                {
                    _captions[z.Id] = p[1];
                }
            }
        }
        else
        {
            _single = SchedulerTimeZones.Find(value)?.Id is { } id && !string.IsNullOrWhiteSpace(value) ? id : "";
        }

        _list.CheckBoxes = multiSelect;
        _hint.Text = multiSelect
            ? "Checked zones get their own hour ruler beside the day and week views."
            : "Empty (Local) uses this computer's time zone.";
        Fill();
    }

    private int L(int v) => LogicalToDeviceUnits(v);

    private void Search_TextChanged(object? sender, EventArgs e)
    {
        Fill();
    }

    private void List_ItemChecked(object? sender, ListItemEventArgs e)
    {
        if (e.Item.Tag is TimeZoneInfo z)
        {
            if (e.Item.Checked)
            {
                _checked.Add(z.Id);
            }
            else
            {
                _checked.Remove(z.Id);
            }
        }
    }

    private void List_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (!_multi && _list.SelectedItems.FirstOrDefault()?.Tag is TimeZoneInfo z)
        {
            _single = z == TimeZoneInfo.Local && _list.SelectedItems.First().Text.StartsWith("(Local)", StringComparison.Ordinal)
                ? ""
                : z.Id;
        }
    }

    private void List_ItemActivate(object? sender, ListItemEventArgs e)
    {
        if (!_multi)
        {
            DialogResult = DialogResult.OK;
            Close();
        }
    }

    private void Fill()
    {
        var q = _search.Text.Trim();
        var ci = CultureInfo.CurrentCulture;
        var now = DateTime.UtcNow;
        _list.Items.Clear();
        XListItem? select = null;
        if (!_multi && (q.Length == 0 || "local".Contains(q, StringComparison.OrdinalIgnoreCase)))
        {
            var local = Row("(Local) " + TimeZoneInfo.Local.DisplayName, TimeZoneInfo.Local, now, ci);
            if (_single.Length == 0)
            {
                select = local;
            }
        }

        foreach (var z in SchedulerTimeZones.All)
        {
            string caption = SchedulerTimeZones.OffsetCaption(z, TimeZoneInfo.ConvertTimeFromUtc(now, z));
            if (q.Length > 0 && !z.DisplayName.Contains(
                q,
                StringComparison.OrdinalIgnoreCase) && !z.Id.Contains(q, StringComparison.OrdinalIgnoreCase)
                && !caption.Replace('−', '-').Contains(q, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var item = Row(z.DisplayName, z, now, ci);
            if (_multi)
            {
                item.Checked = _checked.Contains(z.Id);
            }
            else if (_single.Length > 0 && z.Id.Equals(_single, StringComparison.OrdinalIgnoreCase))
            {
                select = item;
            }
        }

        if (select != null)
        {
            _list.SelectedItem = select;
            _list.EnsureVisible(select);
        }
    }

    private XListItem Row(string text, TimeZoneInfo z, DateTime utcNow, CultureInfo ci)
    {
        var local = TimeZoneInfo.ConvertTimeFromUtc(utcNow, z);
        var item = new XListItem(text)
        {
            Tag = z,
            ToolTipText = z.Id
        };
        item.SubItems.AddRange(local.ToString("t", ci), SchedulerTimeZones.OffsetCaption(z, local));
        _list.Items.Add(item);
        return item;
    }

    /// <summary>
    /// The picked zone id ("" = this computer's zone), or the ';'-separated checked ids in offset order.
    /// </summary>
    public string Value => _multi
        ? string.Join(
            ";",
            SchedulerTimeZones.All
                .Where(z => _checked.Contains(z.Id))
                .Select(z => _captions.TryGetValue(z.Id, out var c) ? $"{z.Id}|{c}" : z.Id))
        : _single;
}
