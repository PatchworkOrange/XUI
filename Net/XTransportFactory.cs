using System.Net.Sockets;

namespace XUI.Net;

public static class XTransportFactory
{
    public static (SocketType SocketType, ProtocolType Protocol, int RawProtocol) Spec(XTransport t)
    {
        if (1 == 0)
        {
        }

        (SocketType, ProtocolType, int) result = t switch
        {
            XTransport.Tcp => (SocketType.Stream, ProtocolType.Tcp, 6),
            XTransport.Udp => (SocketType.Dgram, ProtocolType.Udp, 17),
            XTransport.Sctp => (SocketType.Stream, (ProtocolType)132, 132),
            XTransport.Dccp => (SocketType.Dgram, (ProtocolType)33, 33),
            _ => throw new ArgumentOutOfRangeException("t"),
        };
        if (1 == 0)
        {
        }

        return result;
    }

    public static Socket Create(XTransport transport, AddressFamily family = AddressFamily.InterNetwork)
    {
        var (socketType, protocolType, protocolType2) = Spec(transport);
        try
        {
            return new Socket(family, socketType, protocolType);
        }
        catch (SocketException)
        {
            return new Socket(family, socketType, (ProtocolType)protocolType2);
        }
    }

    public static XTransportSupport Probe(XTransport transport)
    {
        try
        {
            using (Create(transport))
            {
                return new XTransportSupport(transport, Supported: true, "socket created");
            }
        }
        catch (Exception ex)
        {
            return new XTransportSupport(transport, Supported: false, ex.GetType().Name + ": " + ex.Message);
        }
    }

    public static IReadOnlyList<XTransportSupport> ProbeAll()
    {
        List<XTransportSupport> list = new List<XTransportSupport>();
        list.AddRange(Enum.GetValues<XTransport>().Select(Probe));
        return list;
    }

    public static bool IsSupported(XTransport transport)
    {
        return Probe(transport).Supported;
    }
}
