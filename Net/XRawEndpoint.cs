using System.Net;
using System.Net.Sockets;

namespace XUI.Net;

public sealed class XRawEndpoint(XTransport transport, AddressFamily family = AddressFamily.InterNetwork) : IDisposable
{
    private readonly Socket _socket = XTransportFactory.Create(transport, family);

    public XTransport Transport { get; } = transport;

    public Socket Socket => _socket;

    public bool IsStream
    {
        get
        {
            XTransport transport = Transport;
            return transport == XTransport.Tcp || transport == XTransport.Sctp;
        }
    }

    public async Task ConnectAsync(string host, int port, CancellationToken ct = default(CancellationToken))
    {
        IPAddress[] addrs = await Dns.GetHostAddressesAsync(host, ct).ConfigureAwait(continueOnCapturedContext: false);
        await _socket.ConnectAsync(new IPEndPoint(addrs[0], port), ct).ConfigureAwait(continueOnCapturedContext: false);
    }

    public ValueTask<int> SendAsync(ReadOnlyMemory<byte> data, CancellationToken ct = default(CancellationToken))
    {
        return _socket.SendAsync(data, SocketFlags.None, ct);
    }

    public async ValueTask<int> SendToAsync(
        ReadOnlyMemory<byte> data,
        string host,
        int port,
        CancellationToken ct = default(CancellationToken))
    {
        IPAddress[] addrs = await Dns.GetHostAddressesAsync(host, ct).ConfigureAwait(continueOnCapturedContext: false);
        return await _socket
            .SendToAsync(data, SocketFlags.None, new IPEndPoint(addrs[0], port), ct)
            .ConfigureAwait(continueOnCapturedContext: false);
    }

    public ValueTask<int> ReceiveAsync(Memory<byte> buffer, CancellationToken ct = default(CancellationToken))
    {
        return _socket.ReceiveAsync(buffer, SocketFlags.None, ct);
    }

    public void Dispose()
    {
        _socket.Dispose();
    }
}
