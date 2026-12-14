using System.Net;
using System.Net.Sockets;
using System.Text;

namespace XUI.Net;

public sealed class XTcpServer : XSocketBase
{
    private TcpListener? _listener;

    private CancellationTokenSource? _cts;

    private readonly Dictionary<Guid, XServerClient> _clients = new Dictionary<Guid, XServerClient>();

    private readonly Lock _sync = new Lock();

    private int _receiveBufferSize = 8192;

    public bool IsListening => _listener != null;

    public int Port
 { get; private set; }

    public int ReceiveBufferSize
    {
        get
        {
            return _receiveBufferSize;
        }
        set
        {
            _receiveBufferSize = Math.Max(256, value);
        }
    }

    public IReadOnlyList<XServerClient> Clients
    {
        get
        {
            using (_sync.EnterScope())
            {
                return new List<XServerClient>(_clients.Values);
            }
        }
    }

    public int ClientCount
    {
        get
        {
            using (_sync.EnterScope())
            {
                return _clients.Count;
            }
        }
    }

    public event EventHandler<XClientEventArgs>? ClientConnected;

    public event EventHandler<XClientEventArgs>? ClientDisconnected;

    public event EventHandler<XServerDataEventArgs>? DataReceived;

    public void Start(int port, IPAddress? address = null)
    {
        if (IsListening)
        {
            throw new InvalidOperationException("Server is already listening.");
        }

        ArgumentOutOfRangeException.ThrowIfNegative(port, "port");
        ArgumentOutOfRangeException.ThrowIfGreaterThan(port, 65535, "port");
        _listener = new TcpListener(address ?? IPAddress.Any, port);
        _listener.Start();
        Port = ((IPEndPoint)_listener.LocalEndpoint).Port;
        _cts = new CancellationTokenSource();
        AcceptLoopAsync(_cts.Token);
    }

    private async Task AcceptLoopAsync(CancellationToken ct)
    {
        TcpListener listener = _listener;
        try
        {
            while (!ct.IsCancellationRequested)
            {
                XServerClient client = new XServerClient(await listener
                    .AcceptTcpClientAsync(ct)
                    .ConfigureAwait(continueOnCapturedContext: false));
                using (_sync.EnterScope())
                {
                    _clients[client.Id] = client;
                }

                Marshal(() =>
                {
                    ClientConnected?.Invoke(this, new XClientEventArgs(client));
                });
                ServeClientAsync(client, ct);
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

    private async Task ServeClientAsync(XServerClient client, CancellationToken ct)
    {
        byte[] buffer = new byte[_receiveBufferSize];
        try
        {
            while (!ct.IsCancellationRequested)
            {
                int read = await client.Stream
                    .ReadAsync(buffer.AsMemory(0, buffer.Length), ct)
                    .ConfigureAwait(continueOnCapturedContext: false);
                if (read <= 0)
                {
                    break;
                }

                byte[] chunk = new byte[read];
                Buffer.BlockCopy(buffer, 0, chunk, 0, read);
                Marshal(() =>
                {
                    DataReceived?.Invoke(this, new XServerDataEventArgs(client, chunk));
                });
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (IOException)
        {
        }
        catch (ObjectDisposedException)
        {
        }
        catch (Exception ex4)
        {
            Exception ex5 = ex4;
            RaiseError(ex5);
        }
        finally
        {
            using (_sync.EnterScope())
            {
                _clients.Remove(client.Id);
            }

            client.Disconnect();
            Marshal(() =>
            {
                ClientDisconnected?.Invoke(this, new XClientEventArgs(client));
            });
        }
    }

    public async Task BroadcastAsync(byte[] data, CancellationToken ct = default(CancellationToken))
    {
        foreach (XServerClient c in Clients)
        {
            try
            {
                await c.SendAsync(data, ct).ConfigureAwait(continueOnCapturedContext: false);
            }
            catch (Exception ex)
            {
                RaiseError(ex);
            }
        }
    }

    public Task BroadcastAsync(string text, CancellationToken ct = default(CancellationToken))
    {
        return BroadcastAsync(Encoding.UTF8.GetBytes(text), ct);
    }

    public void Stop()
    {
        try
        {
            _cts?.Cancel();
        }
        catch
        {
        }

        foreach (XServerClient client in Clients)
        {
            client.Disconnect();
        }

        using (_sync.EnterScope())
        {
            _clients.Clear();
        }

        try
        {
            _listener?.Stop();
        }
        catch
        {
        }

        _listener = null;
    }

    public override void Dispose()
    {
        Stop();
        _cts?.Dispose();
    }
}
