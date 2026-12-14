using System.Net;
using System.Net.Sockets;
using System.Text;

namespace XUI.Net;

public sealed class XServerClient
{
    private readonly TcpClient _tcp;

    internal NetworkStream Stream
 { get; }

    public Guid Id { get; } = Guid.NewGuid();

    public IPEndPoint? RemoteEndPoint
 { get; }

    public bool IsConnected => _tcp.Connected;

    internal XServerClient(TcpClient tcp)
    {
        _tcp = tcp;
        Stream = tcp.GetStream();
        RemoteEndPoint = tcp.Client.RemoteEndPoint as IPEndPoint;
    }

    public Task SendAsync(byte[] data, CancellationToken ct = default(CancellationToken))
    {
        return Stream.WriteAsync(data, ct).AsTask();
    }

    public Task SendAsync(string text, CancellationToken ct = default(CancellationToken))
    {
        return SendAsync(Encoding.UTF8.GetBytes(text), ct);
    }

    public Task SendLineAsync(string line, CancellationToken ct = default(CancellationToken))
    {
        return SendAsync(Encoding.UTF8.GetBytes(line + "\n"), ct);
    }

    public void Disconnect()
    {
        try
        {
            Stream.Dispose();
        }
        catch
        {
        }

        try
        {
            _tcp.Close();
        }
        catch
        {
        }
    }

    public override string ToString()
    {
        return $"{Id:N} @ {RemoteEndPoint}";
    }
}
