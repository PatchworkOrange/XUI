using System.CodeDom.Compiler;
using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;

namespace XUI.Net;

public static partial class XNetstat
{
    public static List<XNetConnection> TcpConnections()
    {
        IPGlobalProperties iPGlobalProperties = IPGlobalProperties.GetIPGlobalProperties();
        List<XNetConnection> list = new List<XNetConnection>();
        TcpConnectionInformation[] activeTcpConnections = iPGlobalProperties.GetActiveTcpConnections();
        foreach (TcpConnectionInformation tcpConnectionInformation in activeTcpConnections)
        {
            list.Add(new XNetConnection(
                "TCP",
                tcpConnectionInformation.LocalEndPoint,
                tcpConnectionInformation.RemoteEndPoint,
                tcpConnectionInformation.State.ToString()));
        }

        return list;
    }

    public static List<XNetConnection> TcpListeners()
    {
        IPGlobalProperties iPGlobalProperties = IPGlobalProperties.GetIPGlobalProperties();
        List<XNetConnection> list = new List<XNetConnection>();
        IPEndPoint[] activeTcpListeners = iPGlobalProperties.GetActiveTcpListeners();
        foreach (IPEndPoint local in activeTcpListeners)
        {
            list.Add(new XNetConnection("TCP", local, null, "LISTEN"));
        }

        return list;
    }

    public static List<XNetConnection> UdpListeners()
    {
        IPGlobalProperties iPGlobalProperties = IPGlobalProperties.GetIPGlobalProperties();
        List<XNetConnection> list = new List<XNetConnection>();
        IPEndPoint[] activeUdpListeners = iPGlobalProperties.GetActiveUdpListeners();
        foreach (IPEndPoint local in activeUdpListeners)
        {
            list.Add(new XNetConnection("UDP", local, null, ""));
        }

        return list;
    }

    public static List<XNetConnection> All()
    {
        List<XNetConnection> list = new List<XNetConnection>();
        list.AddRange(TcpConnections());
        list.AddRange(TcpListeners());
        list.AddRange(UdpListeners());
        return list;
    }

    public static IEnumerable<XNetConnection> ByPort(IEnumerable<XNetConnection> items, int port)
    {
        return items.Where((XNetConnection c) =>
        {
            int result;
            if (c.Local.Port != port)
            {
                IPEndPoint? remote = c.Remote;
                result = ((remote != null && remote.Port == port) ? 1 : 0);
            }
            else
            {
                result = 1;
            }

            return (byte)result != 0;
        });
    }

    public static string Format(IEnumerable<XNetConnection> items)
    {
        StringBuilder stringBuilder = new StringBuilder();
        StringBuilder stringBuilder2 = stringBuilder;
        StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(8, 3, stringBuilder2);
        handler.AppendFormatted<string>("Proto", -5);
        handler.AppendLiteral(" ");
        handler.AppendFormatted<string>("Local Address", -22);
        handler.AppendLiteral(" ");
        handler.AppendFormatted<string>("Foreign Address", -22);
        handler.AppendLiteral(" State");
        stringBuilder2.AppendLine(ref handler);
        foreach (XNetConnection item in items)
        {
            stringBuilder.AppendLine(item.ToString());
        }

        return stringBuilder.ToString();
    }

    public static List<XNetConnection> TcpConnectionsWithPid()
    {
        if (!OperatingSystem.IsWindows())
        {
            return TcpConnections();
        }

        return TcpConnectionsWithPidWindows();
    }

    [SupportedOSPlatform("windows")]
    private static List<XNetConnection> TcpConnectionsWithPidWindows()
    {
        List<XNetConnection> list = new List<XNetConnection>();
        int pdwSize = 0;
        GetExtendedTcpTable(IntPtr.Zero, ref pdwSize, bOrder: false, 2, 5, 0);
        nint num = Marshal.AllocHGlobal(pdwSize);
        try
        {
            if (GetExtendedTcpTable(num, ref pdwSize, bOrder: false, 2, 5, 0) != 0)
            {
                return TcpConnections();
            }

            int num2 = Marshal.ReadInt32(num);
            nint num3 = num + 4;
            int num4 = Marshal.SizeOf<MIB_TCPROW_OWNER_PID>();
            for (int i = 0; i < num2; i++)
            {
                MIB_TCPROW_OWNER_PID mIB_TCPROW_OWNER_PID = Marshal.PtrToStructure<MIB_TCPROW_OWNER_PID>(num3);
                IPEndPoint local = new IPEndPoint(mIB_TCPROW_OWNER_PID.localAddr, PortFromNetwork(mIB_TCPROW_OWNER_PID.localPort));
                IPEndPoint remote = new IPEndPoint(mIB_TCPROW_OWNER_PID.remoteAddr, PortFromNetwork(mIB_TCPROW_OWNER_PID.remotePort));
                string process = null;
                try
                {
                    process = Process.GetProcessById((int)mIB_TCPROW_OWNER_PID.owningPid).ProcessName;
                }
                catch
                {
                }

                list.Add(new XNetConnection(
                    "TCP",
                    local,
                    remote,
                    TcpStateName(mIB_TCPROW_OWNER_PID.state),
                    (int)mIB_TCPROW_OWNER_PID.owningPid,
                    process));
                num3 += num4;
            }
        }
        finally
        {
            Marshal.FreeHGlobal(num);
        }

        return list;
    }

    private static int PortFromNetwork(uint port)
    {
        return (int)(((port & 0xFF) << 8) | ((port >> 8) & 0xFF));
    }

    private static string TcpStateName(uint s)
    {
        if (1 == 0)
        {
        }

        string result = s switch
        {
            1u => "CLOSED",
            2u => "LISTEN",
            3u => "SYN_SENT",
            4u => "SYN_RCVD",
            5u => "ESTABLISHED",
            6u => "FIN_WAIT1",
            7u => "FIN_WAIT2",
            8u => "CLOSE_WAIT",
            9u => "CLOSING",
            10u => "LAST_ACK",
            11u => "TIME_WAIT",
            12u => "DELETE_TCB",
            _ => $"STATE{s}",
        };
        if (1 == 0)
        {
        }

        return result;
    }

    [SupportedOSPlatform("windows")]
    private unsafe static int GetExtendedTcpTable(
        nint pTcpTable,
        ref int pdwSize,
        [MarshalAs(UnmanagedType.Bool)] bool bOrder,
        int ulAf,
        int tableClass,
        int reserved)
    {
        int _bOrder_native = (bOrder ? 1 : 0);
        int result;
        fixed (int* _pdwSize_native = &pdwSize)
        {
            result = __PInvoke(pTcpTable, _pdwSize_native, _bOrder_native, ulAf, tableClass, reserved);
        }

        return result;
        [DllImport("iphlpapi.dll", EntryPoint = "GetExtendedTcpTable", ExactSpelling = true)]
        unsafe static extern int __PInvoke(
            nint __pTcpTable_native,
            int* __pdwSize_native,
            int __bOrder_native,
            int __ulAf_native,
            int __tableClass_native,
            int __reserved_native);
    }
}
