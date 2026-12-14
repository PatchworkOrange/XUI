using System.ComponentModel;
using System.Diagnostics;
using XUI.Forms;
using XUI.Hosts;
using XUI.Navigation;

namespace XUI.Controls;

/// <summary>
/// Advanced hosts-file editor: lossless line model (comments/blanks/disabled
/// entries preserved), add/edit/delete/toggle/sort, IP and hostname validation,
/// duplicate detection, and save with timestamped backup — escalating to an
/// elevated helper process when the target is protected.
/// </summary>
[ToolboxItem(true)]
[Designer(typeof(XUI.Design.XSmartTagDesigner))]
[XUI.Design.SmartTag(nameof(CurrentPath))]
[Description("Advanced hosts file editor with validation, duplicates check and elevated save.")]
public class XHostsFileEditor : XPanel
{
    private readonly XSystemListView _list = new() { Dock = DockStyle.Fill };

    private readonly XTextBox _filter = new()
    {
        Dock = DockStyle.Fill,
        PlaceholderText = "Filter entries…"
    };

    private readonly XLabel _status = new()
    {
        Dock = DockStyle.Bottom,
        Height = 22,
        TextAlign = ContentAlignment.MiddleLeft
    };

    private List<HostsLine> _lines = [];

    public event EventHandler? LinesChanged;

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string? CurrentPath
 { get; private set; }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string? LastError
 { get; private set; }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string StatusText { get; private set; } = "";

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IReadOnlyList<HostsLine> Lines => _lines;

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public HostsLine? SelectedLine =>
        _list.SelectedItems.Count > 0 ? _list.SelectedItems[0].Tag as HostsLine : null;

    public XHostsFileEditor()
    {
        Padding = Padding.Empty;
        BorderWidth = 0;
        CornerRadius = 0;

        _list.Columns.Add("On", 52);
        _list.Columns.Add("IP address", 150);
        _list.Columns.Add("Hostnames", 360);
        _list.Columns.Add("Comment", 240);
        _list.ItemActivate += List_ItemActivate;
        _list.ContextMenuStrip = BuildItemMenu();

        var bar = new XPanel
        {
            Dock = DockStyle.Top,
            Height = 42,
            Padding = new Padding(6),
            BorderWidth = 0,
            CornerRadius = 0
        };
        var add = new XButton
        {
            Text = "Add…",
            Size = new Size(72, 28),
            Dock = DockStyle.Left
        };
        add.Click += Add_Click;
        var edit = new XButton
        {
            Text = "Edit…",
            Size = new Size(72, 28),
            Dock = DockStyle.Left
        };
        edit.Click += Edit_Click;
        var toggle = new XButton
        {
            Text = "Toggle",
            Size = new Size(76, 28),
            Dock = DockStyle.Left
        };
        toggle.Click += Toggle_Click;
        var delete = new XButton
        {
            Text = "Delete",
            Size = new Size(76, 28),
            Dock = DockStyle.Left
        };
        delete.Click += Delete_Click;
        var sort = new XButton
        {
            Text = "Sort A–Z",
            Size = new Size(84, 28),
            Dock = DockStyle.Left
        };
        sort.Click += Sort_Click;
        _filter.TextChanged += Filter_TextChanged;
        bar.Controls.Add(_filter);
        bar.Controls.Add(sort);
        bar.Controls.Add(delete);
        bar.Controls.Add(toggle);
        bar.Controls.Add(edit);
        bar.Controls.Add(add);

        Controls.Add(_list);
        Controls.Add(_status);
        Controls.Add(bar);
        UpdateStatus();
    }

    // ---------------------------------------------------------------- load / save

    public void LoadText(string text)
    {
        _lines = HostsParser.Parse(text);
        RefreshList();
        UpdateStatus();
        LinesChanged?.Invoke(this, EventArgs.Empty);
    }

    public string ToText() => HostsParser.Render(_lines);

    public bool LoadFromFile(string path)
    {
        try
        {
            string text = File.ReadAllText(path);
            CurrentPath = path;
            LastError = null;
            LoadText(text);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            LastError = ex.Message;
            return false;
        }
    }

    /// <summary>
    /// Saves to <see cref="CurrentPath"/> (or the system hosts file), backing up first.
    /// Falls back to an elevated helper process when the target is protected.
    /// </summary>
    public HostsSaveResult Save()
    {
        string target = CurrentPath ?? HostsFileApplier.SystemHostsPath;
        string text = ToText();
        HostsFileApplier.Backup(target);
        try
        {
            File.WriteAllText(target, text);
            LastError = null;
            UpdateStatus();
            return HostsSaveResult.Saved;
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
        {
            // Protected target: hand off to an elevated instance of this process.
            try
            {
                string temp = Path.Combine(Path.GetTempPath(), "hosts.apply." + Guid.NewGuid().ToString("N") + ".tmp");
                File.WriteAllText(temp, text);
                string? exe = Environment.ProcessPath;
                if (exe == null)
                {
                    LastError = ex.Message;
                    return HostsSaveResult.Failed;
                }

                var psi = new ProcessStartInfo(exe, $"--apply-hosts \"{temp}\" \"{target}\"")
                {
                    UseShellExecute = true,
                    Verb = "runas",
                };
                Process.Start(psi);
                LastError = null;
                return HostsSaveResult.Elevated;
            }
            catch (Exception ex2) when (ex2 is Win32Exception or InvalidOperationException or IOException)
            {
                LastError = ex2.Message;
                return HostsSaveResult.Failed;
            }
        }
    }

    // ---------------------------------------------------------------- editing API

    public HostsLine AddEntry(string ip, IEnumerable<string> hosts, string comment = "", bool enabled = true)
    {
        Validate(ip, hosts);
        var line = HostsLine.CreateEntry(ip.Trim(), hosts.Select(h => h.Trim().TrimEnd('.')), comment, enabled);
        _lines.Add(line);
        RefreshList();
        UpdateStatus();
        LinesChanged?.Invoke(this, EventArgs.Empty);
        return line;
    }

    public bool UpdateEntry(HostsLine line, string ip, IEnumerable<string> hosts, string comment, bool enabled)
    {
        Validate(ip, hosts);
        line.Ip = ip.Trim();
        line.Hosts = hosts.Select(h => h.Trim().TrimEnd('.')).ToList();
        line.Comment = comment;
        line.Kind = enabled ? HostsLineKind.Entry : HostsLineKind.DisabledEntry;
        line.Dirty = true;
        line.Raw = line.Render();
        RefreshList();
        UpdateStatus();
        LinesChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    public void RemoveLine(HostsLine line)
    {
        _lines.Remove(line);
        RefreshList();
        UpdateStatus();
        LinesChanged?.Invoke(this, EventArgs.Empty);
    }

    public void SetEnabled(HostsLine line, bool enabled)
    {
        if (!line.IsEntry)
        {
            return;
        }

        line.Kind = enabled ? HostsLineKind.Entry : HostsLineKind.DisabledEntry;
        line.Dirty = true;
        line.Raw = line.Render();
        RefreshList();
        UpdateStatus();
        LinesChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Sorts entry lines by first hostname (comments/blanks keep their slots).
    /// </summary>
    public void SortEntries()
    {
        var slots = _lines.Select((line, i) => (line, i)).Where(x => x.line.IsEntry).ToList();
        var sorted = slots.Select(x => x.line)
            .OrderBy(l => l.Hosts.FirstOrDefault() ?? "", StringComparer.OrdinalIgnoreCase)
            .ThenBy(l => l.Ip, StringComparer.OrdinalIgnoreCase)
            .ToList();
        for (int i = 0; i < slots.Count; i++)
        {
            _lines[slots[i].i] = sorted[i];
        }

        RefreshList();
        UpdateStatus();
        LinesChanged?.Invoke(this, EventArgs.Empty);
    }

    private static void Validate(string ip, IEnumerable<string> hosts)
    {
        if (!HostsParser.IsValidIp(ip))
        {
            throw new ArgumentException($"Invalid IP address: '{ip}'", nameof(ip));
        }

        var list = hosts?.Select(h => h.Trim()).Where(h => h.Length > 0).ToList() ?? [];
        if (list.Count == 0)
        {
            throw new ArgumentException("At least one hostname is required.", nameof(hosts));
        }

        foreach (string h in list)
        {
            if (!HostsParser.IsValidHostname(h))
            {
                throw new ArgumentException($"Invalid hostname: '{h}'", nameof(hosts));
            }
        }
    }

    // ---------------------------------------------------------------- list rendering

    private void RefreshList()
    {
        string q = _filter.Text.Trim();
        _list.BeginUpdate();
        try
        {
            _list.Items.Clear();
            foreach (var line in _lines.Where(l => l.IsEntry))
            {
                string hosts = string.Join(", ", line.Hosts);
                if (q.Length > 0 &&
                    !line.Ip.Contains(q, StringComparison.OrdinalIgnoreCase) &&
                    !hosts.Contains(q, StringComparison.OrdinalIgnoreCase) &&
                    !line.Comment.Contains(q, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                _list.Items.Add(new ListViewItem(new[]
                {
                    line.Enabled ? "On" : "Off",
                    line.Ip,
                    hosts,
                    line.Comment,
                })
                {
                    Tag = line
                });
            }
        }
        finally
        {
            _list.EndUpdate();
        }
    }

    private void UpdateStatus()
    {
        int entries = _lines.Count(l => l.IsEntry);
        int enabled = _lines.Count(l => l.Enabled);
        var dups = HostsParser.FindDuplicates(_lines);
        string text = $"{entries} entries ({enabled} enabled)";
        if (dups.Count > 0)
        {
            string list = string.Join("; ", dups.Take(3).Select(kv => $"{kv.Key} → {string.Join(", ", kv.Value)}"));
            text += $"  •  Warning: {dups.Count} duplicate hostname(s): {list}";
        }

        StatusText = text;
        _status.Text = text;
    }

    private ContextMenuStrip BuildItemMenu()
    {
        var menu = new ContextMenuStrip();
        var edit = new ToolStripMenuItem("Edit…");
        edit.Click += (_, _) => EditSelected();
        var toggle = new ToolStripMenuItem("Toggle enabled");
        toggle.Click += (_, _) => ToggleSelected();
        var delete = new ToolStripMenuItem("Delete");
        delete.Click += (_, _) => DeleteSelected();
        menu.Items.Add(edit);
        menu.Items.Add(toggle);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(delete);
        return menu;
    }

    // ---------------------------------------------------------------- toolbar handlers

    private void Filter_TextChanged(object? sender, EventArgs e) => RefreshList();

    private void List_ItemActivate(object? sender, EventArgs e) => EditSelected();

    private void Add_Click(object? sender, EventArgs e)
    {
        using var dlg = new HostsEntryDialog("Add entry", "127.0.0.1", "", "", enabled: true);
        if (dlg.ShowDialog(this) == DialogResult.OK)
        {
            try
            {
                AddEntry(dlg.Ip, dlg.HostsList, dlg.CommentText, dlg.EnabledValue);
            }
            catch (ArgumentException ex)
            {
                ShowWarning(ex.Message);
            }
        }
    }

    private void Edit_Click(object? sender, EventArgs e) => EditSelected();

    private void Toggle_Click(object? sender, EventArgs e) => ToggleSelected();

    private void Delete_Click(object? sender, EventArgs e) => DeleteSelected();

    private void Sort_Click(object? sender, EventArgs e) => SortEntries();

    private void EditSelected()
    {
        if (SelectedLine is not { } line)
        {
            return;
        }

        using var dlg = new HostsEntryDialog("Edit entry", line.Ip, string.Join(" ", line.Hosts), line.Comment, line.Enabled);
        if (dlg.ShowDialog(this) == DialogResult.OK)
        {
            try
            {
                UpdateEntry(line, dlg.Ip, dlg.HostsList, dlg.CommentText, dlg.EnabledValue);
            }
            catch (ArgumentException ex)
            {
                ShowWarning(ex.Message);
            }
        }
    }

    private void ToggleSelected()
    {
        if (SelectedLine is { } line)
        {
            SetEnabled(line, !line.Enabled);
        }
    }

    private void DeleteSelected()
    {
        if (SelectedLine is not { } line)
        {
            return;
        }

        var ans = XMessageBox.Show(this,
            $"Delete entry '{line.Ip} {string.Join(" ", line.Hosts)}'?", "Hosts editor",
            MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
        if (ans == DialogResult.Yes)
        {
            RemoveLine(line);
        }
    }

    private void ShowWarning(string message) =>
        XMessageBox.Show(this, message, "Hosts editor", MessageBoxButtons.OK, MessageBoxIcon.Warning);

    // ---------------------------------------------------------------- edit dialog
}
