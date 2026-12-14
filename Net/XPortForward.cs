using System.Net;
using System.Net.Sockets;

namespace XUI.Net;

public sealed class XPortForward : IDisposable
{
    private readonly TcpListener _listener;

    private readonly string _remoteHost;

    private readonly int _remotePort;

    private readonly XProxyInfo? _proxy;

    private CancellationTokenSource? _cts;

    private long _active;

    public int LocalPort
 { get; private set; }

    public long ActiveConnections => Interlocked.Read(in _active);

    public event EventHandler<string>? Log;

    public XPortForward(int localPort, string remoteHost, int remotePort, XProxyInfo? proxy = null, IPAddress? bind = null)
    {
        _remoteHost = remoteHost;
        _remotePort = remotePort;
        _proxy = proxy;
        _listener = new TcpListener(bind ?? IPAddress.Loopback, localPort);
    }

    public void Start()
    {
        _listener.Start();
        LocalPort = ((IPEndPoint)_listener.LocalEndpoint).Port;
        _cts = new CancellationTokenSource();
        AcceptLoopAsync(_cts.Token);
        Log?.Invoke(this, $"Listening on 127.0.0.1:{LocalPort} -> {_remoteHost}:{_remotePort}");
    }

    private async Task AcceptLoopAsync(CancellationToken ct)
    {
        try
        {
            while (!ct.IsCancellationRequested)
            {
                HandleAsync(await _listener.AcceptTcpClientAsync(ct).ConfigureAwait(continueOnCapturedContext: false), ct);
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (ObjectDisposedException)
        {
        }
    }

    private async Task HandleAsync(TcpClient inbound, CancellationToken ct)
    {
        Interlocked.Increment(ref _active);
        TcpClient outbound = null;
        try
        {
            TcpClient tcpClient = (((object)_proxy != null)
                ? (await XProxy.ConnectAsync(_proxy, _remoteHost, _remotePort, 15000, ct).ConfigureAwait(continueOnCapturedContext: false))
                : new TcpClient());
            outbound = tcpClient;
            if ((object)_proxy == null)
            {
                await outbound.ConnectAsync(_remoteHost, _remotePort, ct).ConfigureAwait(continueOnCapturedContext: false);
            }

            using (inbound)
            {
                using (outbound)
                {
                    NetworkStream a = inbound.GetStream();
                    NetworkStream b = outbound.GetStream();
                    Task t1 = a.CopyToAsync(b, ct);
                    Task t2 = b.CopyToAsync(a, ct);
                    await Task.WhenAny(t1, t2).ConfigureAwait(continueOnCapturedContext: false);
                }
            }
        }
        catch (Exception ex)
        {
            Exception ex2 = ex;
            Log?.Invoke(this, "Pipe closed: " + ex2.Message);
        }
        finally
        {
            Interlocked.Decrement(ref _active);
            inbound.Dispose();
            outbound?.Dispose();
        }
    }

    public void Stop()
    {
        _cts?.Cancel();
        try
        {
            _listener.Stop();
        }
        catch
        {
        }
    }

    public void Dispose()
    {
        Stop();
        _cts?.Dispose();
    }
}
