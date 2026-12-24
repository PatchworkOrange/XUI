using System.ComponentModel;
using System.Diagnostics;
using System.Net;
using System.Runtime.InteropServices;
using XUI.Navigation;

namespace XUI.Controls;

/// <summary>
/// Live TCP/UDP connection list (CurrPorts-style): protocol, local/remote endpoints,
/// state, PID and process name for IPv4 and IPv6, with filter and auto-refresh.
/// </summary>
[ToolboxItem(true)]
[Designer("XUI.Design.XSmartTagDesigner, XUI")]
[XUI.Design.SmartTag(nameof(RefreshIntervalMs), nameof(AutoRefresh))]
[Description("Live TCP/UDP connection list with filter and auto-refresh.")]
public partial class XConnectionList : XPanel
{
    private readonly XSystemListView _list = new() { Dock = DockStyle.Fill };

    private readonly XTextBox _filter = new()
    {
        Dock = DockStyle.Fill,
        PlaceholderText = "Filter connections…"
    };

    private readonly System.Windows.Forms.Timer _timer = new();
    private List<ConnRow> _snapshot = [];
    private int _refreshIntervalMs = 3000;

    private const int AF_INET = 2;
    private const int AF_INET6 = 23;

    [LibraryImport("iphlpapi.dll", SetLastError = true)]
    private static partial uint GetExtendedTcpTable(
        IntPtr pTcpTable,
        ref int pdwSize,
        [MarshalAs(UnmanagedType.Bool)] bool sort,
        int ipFamily,
        int tableClass,
        int reserved);

    [LibraryImport("iphlpapi.dll", SetLastError = true)]
    private static partial uint GetExtendedUdpTable(
        IntPtr pUdpTable,
        ref int pdwSize,
        [MarshalAs(UnmanagedType.Bool)] bool sort,
        int ipFamily,
        int tableClass,
        int reserved);

    public XConnectionList()
    {
        Padding = Padding.Empty;
        BorderWidth = 0;
        CornerRadius = 0;

        _list.Columns.Add("Protocol", 70);
        _list.Columns.Add("Local address", 190);
        _list.Columns.Add("Remote address", 190);
        _list.Columns.Add("State", 110);
        _list.Columns.Add("PID", 60);
        _list.Columns.Add("Process", 170);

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
        _filter.TextChanged += Filter_TextChanged;
        bar.Controls.Add(_filter);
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

    [Category("Behavior"), DefaultValue(3000), Description("Auto-refresh interval in milliseconds (minimum 500).")]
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
    public int SelectedPid =>
        _list.SelectedItems.Count > 0 && _list.SelectedItems[0].Tag is int pid ? pid : -1;

    public new void Refresh()
    {
        var rows = new List<ConnRow>();
        var procCache = new Dictionary<int, string>();
        string ProcName(int pid)
        {
            if (procCache.TryGetValue(pid, out var n))
            {
                return n;
            }

            string name = "—";
            if (pid > 0)
            {
                try
                {
                    using var p = Process.GetProcessById(pid);
                    name = p.ProcessName;
                }
                catch (Exception ex) when (ex is ArgumentException or Win32Exception or InvalidOperationException)
                {
                }
            }

            procCache[pid] = name;
            return name;
        }

        foreach (var r in ReadTcp(AF_INET))
        {
            rows.Add(new ConnRow("TCP", r.Local, r.Remote, r.State, r.Pid, ProcName(r.Pid)));
        }

        foreach (var r in ReadTcp(AF_INET6))
        {
            rows.Add(new ConnRow("TCP6", r.Local, r.Remote, r.State, r.Pid, ProcName(r.Pid)));
        }

        foreach (var r in ReadUdp(AF_INET))
        {
            rows.Add(new ConnRow("UDP", r.Local, "*:*", "LISTEN*", r.Pid, ProcName(r.Pid)));
        }

        foreach (var r in ReadUdp(AF_INET6))
        {
            rows.Add(new ConnRow("UDP6", r.Local, "*:*", "LISTEN*", r.Pid, ProcName(r.Pid)));
        }

        _snapshot = rows;
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        string q = _filter.Text.Trim();
        int selectedPid = SelectedPid;
        _list.BeginUpdate();
        try
        {
            _list.Items.Clear();
            foreach (var r in _snapshot)
            {
                if (q.Length > 0 &&
                    !r.Local.Contains(q, StringComparison.OrdinalIgnoreCase) &&
                    !r.Remote.Contains(q, StringComparison.OrdinalIgnoreCase) &&
                    !r.Process.Contains(q, StringComparison.OrdinalIgnoreCase) &&
                    !r.Pid.ToString().Contains(q, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var item = new ListViewItem(new[] { r.Protocol, r.Local, r.Remote, r.State, r.Pid.ToString(), r.Process }) { Tag = r.Pid };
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

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _timer.Dispose();
        }

        base.Dispose(disposing);
    }

    private static readonly string[] TcpStates =
    [
        "CLOSED", "LISTEN", "SYN-SENT", "SYN-RECEIVED", "ESTABLISHED",
        "FIN-WAIT-1", "FIN-WAIT-2", "CLOSE-WAIT", "CLOSING", "LAST-ACK", "TIME-WAIT", "DELETE-TCB",
    ];

    private static IEnumerable<RawConn> ReadTcp(int family)
    {
        byte[]? table = GetTable(family, tcp: true);
        if (table is null || table.Length < 4)
        {
            yield break;
        }

        int count = BitConverter.ToInt32(table, 0);
        if (family == AF_INET)
        {
            // MIB_TCPROW_OWNER_PID: state, localAddr, localPort, remoteAddr, remotePort, pid (24 bytes).
            for (int i = 0; i < count; i++)
            {
                int o = 4 + i * 24;
                if (o + 24 > table.Length)
                {
                    break;
                }

                int state = BitConverter.ToInt32(table, o);
                string local = $"{FmtIp(table.AsSpan(o + 4, 4))}:{PortAt(table, o + 8)}";
                string remote = $"{FmtIp(table.AsSpan(o + 12, 4))}:{PortAt(table, o + 16)}";
                int pid = BitConverter.ToInt32(table, o + 20);
                yield return new RawConn(local, remote, state is >= 1 and <= 12 ? TcpStates[state - 1] : state.ToString(), pid);
            }
        }
        else
        {
            // MIB_TCPROW_OWNER_PID (IPv6): state, localAddr16, localScope, localPort, remoteAddr16, remoteScope, remotePort, pid (56 bytes).
            for (int i = 0; i < count; i++)
            {
                int o = 4 + i * 56;
                if (o + 56 > table.Length)
                {
                    break;
                }

                int state = BitConverter.ToInt32(table, o);
                string local = $"{FmtIp(table.AsSpan(o + 4, 16))}:{PortAt(table, o + 24)}";
                string remote = $"{FmtIp(table.AsSpan(o + 28, 16))}:{PortAt(table, o + 48)}";
                int pid = BitConverter.ToInt32(table, o + 52);
                yield return new RawConn(local, remote, state is >= 1 and <= 12 ? TcpStates[state - 1] : state.ToString(), pid);
            }
        }
    }

    private static IEnumerable<RawConn> ReadUdp(int family)
    {
        byte[]? table = GetTable(family, tcp: false);
        if (table is null || table.Length < 4)
        {
            yield break;
        }

        int count = BitConverter.ToInt32(table, 0);
        if (family == AF_INET)
        {
            // MIB_UDPROW_OWNER_PID: localAddr, localPort, pid (12 bytes).
            for (int i = 0; i < count; i++)
            {
                int o = 4 + i * 12;
                if (o + 12 > table.Length)
                {
                    break;
                }

                string local = $"{FmtIp(table.AsSpan(o, 4))}:{PortAt(table, o + 4)}";
                int pid = BitConverter.ToInt32(table, o + 8);
                yield return new RawConn(local, "", "", pid);
            }
        }
        else
        {
            // MIB_UDPROW_OWNER_PID IPv6: localAddr16, localScope, localPort, pid (28 bytes).
            for (int i = 0; i < count; i++)
            {
                int o = 4 + i * 28;
                if (o + 28 > table.Length)
                {
                    break;
                }

                string local = $"{FmtIp(table.AsSpan(o, 16))}:{PortAt(table, o + 20)}";
                int pid = BitConverter.ToInt32(table, o + 24);
                yield return new RawConn(local, "", "", pid);
            }
        }
    }

    private static byte[]? GetTable(int family, bool tcp)
    {
        int size = 0;
        uint rc = tcp
            ? GetExtendedTcpTable(IntPtr.Zero, ref size, false, family, 5, 0)   // TCP_TABLE_OWNER_PID_ALL
            : GetExtendedUdpTable(IntPtr.Zero, ref size, false, family, 1, 0);  // UDP_TABLE_OWNER_PID
        if (size <= 0)
        {
            return null;
        }

        IntPtr buf = Marshal.AllocHGlobal(size);
        try
        {
            rc = tcp
                ? GetExtendedTcpTable(buf, ref size, false, family, 5, 0)
                : GetExtendedUdpTable(buf, ref size, false, family, 1, 0);
            if (rc != 0)
            {
                return null;
            }

            var bytes = new byte[size];
            Marshal.Copy(buf, bytes, 0, size);
            return bytes;
        }
        finally
        {
            Marshal.FreeHGlobal(buf);
        }
    }

    /// <summary>
    /// Ports in the IP Helper tables are stored in network byte order.
    /// </summary>
    private static int PortAt(byte[] buf, int offset) => (buf[offset] << 8) | buf[offset + 1];

    private static string FmtIp(ReadOnlySpan<byte> bytes) => new IPAddress(bytes).ToString();
}
