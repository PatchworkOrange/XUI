using System.Net.WebSockets;
using System.Text;

namespace XUI.Net;

public sealed class XWebSocket : XSocketBase
{
    private ClientWebSocket? _ws;

    private CancellationTokenSource? _cts;

    private int _bufferSize = 16384;

    private int _closed;

    public bool IsOpen
    {
        get
        {
            ClientWebSocket? ws = _ws;
            return ws != null && ws.State == WebSocketState.Open;
        }
    }

    public WebSocketState State => _ws?.State ?? WebSocketState.None;

    public int ReceiveBufferSize
    {
        get
        {
            return _bufferSize;
        }
        set
        {
            _bufferSize = Math.Max(1024, value);
        }
    }

    public event EventHandler? Opened;

    public event EventHandler? Closed;

    public event EventHandler<XWsTextEventArgs>? TextReceived;

    public event EventHandler<XWsBinaryEventArgs>? BinaryReceived;

    public async Task ConnectAsync(string uri, CancellationToken ct = default(CancellationToken))
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(uri, "uri");
        Close(raise: false);
        _ws = new ClientWebSocket();
        await _ws.ConnectAsync(new Uri(uri), ct).ConfigureAwait(continueOnCapturedContext: false);
        Marshal(() =>
        {
            Opened?.Invoke(this, EventArgs.Empty);
        });
        _cts = new CancellationTokenSource();
        ReceiveLoopAsync(_cts.Token);
    }

    private async Task ReceiveLoopAsync(CancellationToken ct)
    {
        ClientWebSocket ws = _ws;
        byte[] buffer = new byte[_bufferSize];
        MemoryStream acc = new MemoryStream();
        try
        {
            while (!ct.IsCancellationRequested && ws.State == WebSocketState.Open)
            {
                acc.SetLength(0L);
                WebSocketReceiveResult res;
                do
                {
                    res = await ws.ReceiveAsync(new ArraySegment<byte>(buffer), ct).ConfigureAwait(continueOnCapturedContext: false);
                    if (res.MessageType == WebSocketMessageType.Close)
                    {
                        await ws
                            .CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "bye", CancellationToken.None)
                            .ConfigureAwait(continueOnCapturedContext: false);
                        Close(raise: true);
                        return;
                    }

                    acc.Write(buffer, 0, res.Count);
                }
                while (!res.EndOfMessage);
                byte[] payload = acc.ToArray();
                if (res.MessageType == WebSocketMessageType.Text)
                {
                    Marshal(() =>
                    {
                        TextReceived?.Invoke(this, new XWsTextEventArgs(Encoding.UTF8.GetString(payload)));
                    });
                }
                else
                {
                    Marshal(() =>
                    {
                        BinaryReceived?.Invoke(this, new XWsBinaryEventArgs(payload));
                    });
                }
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (WebSocketException)
        {
        }
        catch (Exception ex3)
        {
            Exception ex4 = ex3;
            RaiseError(ex4);
        }
        finally
        {
            Close(raise: true);
        }
    }

    public Task SendAsync(string text, CancellationToken ct = default(CancellationToken))
    {
        ClientWebSocket ws = _ws;
        if (ws == null || ws.State != WebSocketState.Open)
        {
            throw new InvalidOperationException("WebSocket is not open.");
        }

        return _ws.SendAsync(Encoding.UTF8.GetBytes(text), WebSocketMessageType.Text, endOfMessage: true, ct);
    }

    public Task SendAsync(byte[] data, CancellationToken ct = default(CancellationToken))
    {
        ClientWebSocket ws = _ws;
        if (ws == null || ws.State != WebSocketState.Open)
        {
            throw new InvalidOperationException("WebSocket is not open.");
        }

        return _ws.SendAsync(data, WebSocketMessageType.Binary, endOfMessage: true, ct);
    }

    public async Task CloseAsync(CancellationToken ct = default(CancellationToken))
    {
        ClientWebSocket ws = _ws;
        if (ws != null && ws.State == WebSocketState.Open)
        {
            try
            {
                await _ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "bye", ct).ConfigureAwait(continueOnCapturedContext: false);
            }
            catch
            {
            }
        }

        Close(raise: true);
    }

    private void Close(bool raise)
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
            _ws?.Dispose();
        }
        catch
        {
        }

        _ws = null;
        if (raise && Interlocked.Exchange(ref _closed, 1) == 0)
        {
            Marshal(() =>
            {
                Closed?.Invoke(this, EventArgs.Empty);
            });
        }
        else if (!raise)
        {
            _closed = 0;
        }
    }

    public override void Dispose()
    {
        Close(raise: false);
        _cts?.Dispose();
    }
}
