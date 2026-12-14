using System.Net;
using System.Net.Sockets;
using System.Text;

namespace XUI.Net;

public sealed class XUdpSocket : XSocketBase
{
    private UdpClient? _udp;

    private CancellationTokenSource? _cts;

    public bool IsListening => _udp != null && _cts != null;

    public int LocalPort
 { get; private set; }

    public bool EnableBroadcast
 { get; set; }

    public event EventHandler<XDataEventArgs>? DatagramReceived;

    public void Bind(int port = 0, IPAddress? address = null)
    {
        Close();
        _udp = new UdpClient(new IPEndPoint(address ?? IPAddress.Any, port))
        {
            EnableBroadcast = EnableBroadcast
        };
        LocalPort = ((IPEndPoint)_udp.Client.LocalEndPoint).Port;
        _cts = new CancellationTokenSource();
        ReceiveLoopAsync(_cts.Token);
    }

    private async Task ReceiveLoopAsync(CancellationToken ct)
    {
        UdpClient udp = _udp;
        try
        {
            while (!ct.IsCancellationRequested)
            {
                UdpReceiveResult res = await udp.ReceiveAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
                Marshal(() =>
                {
                    DatagramReceived?.Invoke(this, new XDataEventArgs(res.Buffer, res.RemoteEndPoint));
                });
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (ObjectDisposedException)
        {
        }
        catch (Exception ex3)
        {
            Exception ex4 = ex3;
            RaiseError(ex4);
        }
    }

    public async Task SendAsync(byte[] data, string host, int port, CancellationToken ct = default(CancellationToken))
    {
        ArgumentNullException.ThrowIfNull(data, "data");
        if (_udp == null)
        {
            _udp = new UdpClient
            {
                EnableBroadcast = EnableBroadcast
            };
        }

        await _udp.SendAsync(data, data.Length, host, port).WaitAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
    }

    public Task SendAsync(string text, string host, int port, CancellationToken ct = default(CancellationToken))
    {
        return SendAsync(Encoding.UTF8.GetBytes(text), host, port, ct);
    }

    public void Close()
    {
        try
        {
            _cts?.Cancel();
        }
        catch
        {
        }

        try
        {
            _udp?.Dispose();
        }
        catch
        {
        }

        _udp = null;
        _cts?.Dispose();
        _cts = null;
    }

    public override void Dispose()
    {
        Close();
    }
}
