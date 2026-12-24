using System.ComponentModel;
using System.Diagnostics;
using XUI.Navigation;

namespace XUI.Controls;

/// <summary>
/// Live process browser: filterable list (name, PID, memory, threads, CPU time)
/// with Refresh and Kill actions and periodic auto-refresh.
/// </summary>
[ToolboxItem(true)]
[Designer("XUI.Design.XSmartTagDesigner, XUI")]
[XUI.Design.SmartTag(nameof(RefreshIntervalMs), nameof(AutoRefresh))]
[Description("Live process list with filter, refresh and kill.")]
public partial class XProcessList : XPanel
{
    private readonly XSystemListView _list = new() { Dock = DockStyle.Fill };

    private readonly XTextBox _filter = new()
    {
        Dock = DockStyle.Fill,
        PlaceholderText = "Filter processes…"
    };

    private readonly System.Windows.Forms.Timer _timer = new();
    private List<ProcessRow> _snapshot = [];
    private int _refreshIntervalMs = 5000;

    public event EventHandler<int>? ProcessKilled;

    public XProcessList()
    {
        Padding = Padding.Empty;
        BorderWidth = 0;
        CornerRadius = 0;

        _list.Columns.Add("Process", 180);
        _list.Columns.Add("PID", 70);
        _list.Columns.Add("Memory", 110);
        _list.Columns.Add("Threads", 70);
        _list.Columns.Add("CPU time", 120);

        var bar = new XPanel
        {
            Dock = DockStyle.Top,
            Height = 40,
            Padding = new Padding(6),
            BorderWidth = 0,
            CornerRadius = 0
        };
        var refresh = new XButton
        {
            Text = "Refresh",
            Size = new Size(80, 28),
            Dock = DockStyle.Left
        };
        refresh.Click += Refresh_Click;
        var kill = new XButton
        {
            Text = "Kill process",
            Size = new Size(104, 28),
            Dock = DockStyle.Left
        };
        kill.Click += Kill_Click;
        _filter.TextChanged += Filter_TextChanged;
        bar.Controls.Add(_filter);
        bar.Controls.Add(kill);
        bar.Controls.Add(refresh);

        Controls.Add(_list);
        Controls.Add(bar);

        _timer.Interval = _refreshIntervalMs;
        _timer.Tick += Timer_Tick;
    }

    private bool _autoRefresh = true;

    [Browsable(true), Category("Behavior"), DefaultValue(true)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    [Description("Refresh periodically while this control is visible at runtime.")]
    public bool AutoRefresh
    {
        get => _autoRefresh;
        set
        {
            if (_autoRefresh == value)
            {
                return;
            }

            _autoRefresh = value;
            UpdateRefreshTimer();
        }
    }

    protected override void OnCreateControl()
    {
        base.OnCreateControl();
        UpdateRefreshTimer();
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        UpdateRefreshTimer();
    }

    private void UpdateRefreshTimer()
    {
        if (IsDisposed || Disposing || _timer == null)
        {
            return;
        }

        bool run = _autoRefresh && Created && Visible && !DesignEnvironment.IsDesignMode(this);
        if (_timer.Enabled == run)
        {
            return;
        }

        _timer.Enabled = run;
        if (run)
        {
            Refresh();
        }
    }

    [Category("Behavior"), DefaultValue(5000), Description("Auto-refresh interval in milliseconds (minimum 500).")]
    [Browsable(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public int RefreshIntervalMs
    {
        get => _refreshIntervalMs;
        set
        {
            _refreshIntervalMs = Math.Max(500, value);
            _timer.Interval = _refreshIntervalMs;
        }
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int SelectedProcessId =>
        _list.SelectedItems.Count > 0 && _list.SelectedItems[0].Tag is int pid ? pid : -1;

    public new void Refresh()
    {
        var rows = new List<ProcessRow>();
        foreach (var p in Process.GetProcesses())
        {
            try
            {
                string name = p.ProcessName;
                int pid = p.Id;
                long mem = 0;
                int threads = 0;
                TimeSpan cpu = TimeSpan.Zero;
                try
                {
                    mem = p.WorkingSet64;
                }
                catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
                {
                }

                try
                {
                    threads = p.Threads.Count;
                }
                catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
                {
                }

                try
                {
                    cpu = p.TotalProcessorTime;
                }
                catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
                {
                }

                rows.Add(new ProcessRow(pid, name, mem, threads, cpu));
            }
            catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or ArgumentException)
            {
                // Process exited mid-enumeration; skip it.
            }
            finally
            {
                p.Dispose();
            }
        }

        rows.Sort((a, b) =>
        {
            int c = string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
            return c != 0 ? c : a.Pid.CompareTo(b.Pid);
        });
        _snapshot = rows;
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        string q = _filter.Text.Trim();
        int selectedPid = SelectedProcessId;
        _list.BeginUpdate();
        try
        {
            _list.Items.Clear();
            foreach (var r in _snapshot)
            {
                if (q.Length > 0 && !r.Name.Contains(q, StringComparison.OrdinalIgnoreCase) &&
                    !r.Pid.ToString().Contains(q, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                string mem = r.MemoryBytes >= 1024L * 1024 * 1024
                    ? $"{r.MemoryBytes / (1024.0 * 1024 * 1024):0.00} GB"
                    : $"{r.MemoryBytes / (1024.0 * 1024):0} MB";
                string cpu = r.CpuTime.TotalDays >= 1
                    ? $"{(int)r.CpuTime.TotalDays}d {r.CpuTime.Hours:00}:{r.CpuTime.Minutes:00}:{r.CpuTime.Seconds:00}"
                    : $"{r.CpuTime.Hours:00}:{r.CpuTime.Minutes:00}:{r.CpuTime.Seconds:00}";
                var item = new ListViewItem(new[] { r.Name, r.Pid.ToString(), mem, r.Threads.ToString(), cpu }) { Tag = r.Pid };
                _list.Items.Add(item);
                if (r.Pid == selectedPid)
                {
                    item.Selected = true;
                }
            }
        }
        finally
        {
            _list.EndUpdate();
        }
    }

    private void Filter_TextChanged(object? sender, EventArgs e) => ApplyFilter();

    private void Timer_Tick(object? sender, EventArgs e)
    {
        if (!IsDisposed && !Disposing && Visible && _autoRefresh)
        {
            Refresh();
        }
    }

    private void Refresh_Click(object? sender, EventArgs e) => Refresh();

    private void Kill_Click(object? sender, EventArgs e)
    {
        int pid = SelectedProcessId;
        if (pid < 0)
        {
            return;
        }

        try
        {
            using var p = Process.GetProcessById(pid);
            p.Kill();
            p.WaitForExit(3000);
            ProcessKilled?.Invoke(this, pid);
            Refresh();
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or ArgumentException)
        {
            XUI.Forms.XMessageBox.Show(this, ex.Message, "Process list", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _timer.Dispose();
        }

        base.Dispose(disposing);
    }
}
