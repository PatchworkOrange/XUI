using System.CodeDom.Compiler;
using System.Diagnostics;

namespace XUI.Net;

public static partial class XNetstat
{
    private struct MIB_TCPROW_OWNER_PID
    {
        public uint state;

        public uint localAddr;

        public uint localPort;

        public uint remoteAddr;

        public uint remotePort;

        public uint owningPid;
    }
}
