using System.Net;
using System.Net.Sockets;
using System.Text;

namespace XUI.Net;

public sealed class XTcpClient : XSocketBase
{
    private TcpClient? _client;

    private NetworkStream? _stream;

    private CancellationTokenSource? _cts;

    private readonly StringBuilder _lineBuffer = new StringBuilder();

    private int _receiveBufferSize = 8192;

    private int _closed;

    public bool LineMode
 { get; set; }

    public bool IsConnected => _client?.Connected ?? false;

    public EndPoint? RemoteEndPoint => _client?.Client.RemoteEndPoint;

    public EndPoint? LocalEndPoint => _client?.Client.LocalEndPoint;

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

    public event EventHandler? Connected;

    public event EventHandler? Disconnected;

    public event EventHandler<XDataEventArgs>? DataReceived;

    public event EventHandler<XLineEventArgs>? LineReceived;

    public XTcpClient()
    {
    }

    internal XTcpClient(TcpClient connected)
    {
        _client = connected;
        _stream = connected.GetStream();
    }

    public async Task ConnectAsync(string host, int port, int timeoutMs = 10000, CancellationToken ct = default(CancellationToken))
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(host, "host");
        Close(raiseEvent: false);
        _client = new TcpClient();
        using (CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(ct))
        {
            timeout.CancelAfter(timeoutMs);
            await _client.ConnectAsync(host, port, timeout.Token).ConfigureAwait(continueOnCapturedContext: false);
        }

        _stream = _client.GetStream();
        Marshal(() =>
        {
            Connected?.Invoke(this, EventArgs.Empty);
        });
        StartReceiveLoop();
    }

    public void Connect(string host, int port, int timeoutMs = 10000)
    {
        ConnectAsync(host, port, timeoutMs).GetAwaiter().GetResult();
    }

    internal void BeginReceive()
    {
        StartReceiveLoop();
    }

    private void StartReceiveLoop()
    {
        _cts = new CancellationTokenSource();
        ReceiveLoopAsync(_cts.Token);
    }

    private async Task ReceiveLoopAsync(CancellationToken ct)
    {
        NetworkStream stream = _stream;
        byte[] buffer = new byte[_receiveBufferSize];
        try
        {
            while (!ct.IsCancellationRequested)
            {
                int read = await stream.ReadAsync(buffer.AsMemory(0, buffer.Length), ct).ConfigureAwait(continueOnCapturedContext: false);
                if (read <= 0)
                {
                    break;
                }

                byte[] chunk = new byte[read];
                Buffer.BlockCopy(buffer, 0, chunk, 0, read);
                Marshal(() =>
                {
                    DataReceived?.Invoke(this, new XDataEventArgs(chunk, RemoteEndPoint));
                });
                if (LineMode)
                {
                    ExtractLines(chunk);
                }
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
            Close(raiseEvent: true);
        }
    }

    private void ExtractLines(byte[] chunk)
    {
        _lineBuffer.Append(Encoding.UTF8.GetString(chunk));
        string text = _lineBuffer.ToString();
        int num;
        while ((num = text.IndexOf('\n')) >= 0)
        {
            string line = text.Substring(0, num).TrimEnd('\r');
            text = text.Substring(num + 1);
            Marshal(() =>
            {
                LineReceived?.Invoke(this, new XLineEventArgs(line));
            });
        }

        _lineBuffer.Clear();
        _lineBuffer.Append(text);
    }

    public async Task SendAsync(byte[] data, CancellationToken ct = default(CancellationToken))
    {
        ArgumentNullException.ThrowIfNull(data, "data");
        if (_stream == null)
        {
            throw new InvalidOperationException("Not connected.");
        }

        await _stream.WriteAsync(data, ct).ConfigureAwait(continueOnCapturedContext: false);
    }

    public Task SendAsync(string text, CancellationToken ct = default(CancellationToken))
    {
        return SendAsync(Encoding.UTF8.GetBytes(text), ct);
    }

    public Task SendLineAsync(string line, CancellationToken ct = default(CancellationToken))
    {
        return SendAsync(Encoding.UTF8.GetBytes(line + "\n"), ct);
    }

    public void Send(byte[] data)
    {
        SendAsync(data).GetAwaiter().GetResult();
    }

    public void Disconnect()
    {
        Close(raiseEvent: true);
    }

    private void Close(bool raiseEvent)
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
            _stream?.Dispose();
        }
        catch
        {
        }

        try
        {
            _client?.Close();
        }
        catch
        {
        }

        _stream = null;
        _client = null;
        if (raiseEvent && Interlocked.Exchange(ref _closed, 1) == 0)
        {
            Marshal(() =>
            {
                Disconnected?.Invoke(this, EventArgs.Empty);
            });
        }
    }

    public override void Dispose()
    {
        Close(raiseEvent: false);
        _cts?.Dispose();
    }
}
