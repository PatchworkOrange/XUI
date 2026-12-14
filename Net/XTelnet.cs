using System.Net.Sockets;
using System.Text;

namespace XUI.Net;

public sealed class XTelnet : IDisposable
{
    private readonly TcpClient _client = new TcpClient();

    private NetworkStream? _stream;

    private readonly IacParser _parser = new IacParser();

    public bool IsConnected => _client.Connected;

    public Encoding Encoding { get; set; } = System.Text.Encoding.UTF8;

    public event EventHandler<string>? TextReceived;

    public event EventHandler<TelnetNegotiation>? Negotiated;

    public event EventHandler? Disconnected;

    public async Task ConnectAsync(string host, int port = 23, int timeoutMs = 15000, CancellationToken ct = default(CancellationToken))
    {
        using CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(ct);
        linked.CancelAfter(timeoutMs);
        await _client.ConnectAsync(host, port, linked.Token).ConfigureAwait(continueOnCapturedContext: false);
        _stream = _client.GetStream();
        Task.Run(() => ReceiveLoopAsync(ct), ct);
    }

    private async Task ReceiveLoopAsync(CancellationToken ct)
    {
        byte[] buf = new byte[4096];
        try
        {
            while (!ct.IsCancellationRequested)
            {
                int n = await _stream.ReadAsync(buf.AsMemory(), ct).ConfigureAwait(continueOnCapturedContext: false);
                if (n == 0)
                {
                    break;
                }

                var (text, replies) = _parser.Feed(buf.AsSpan(0, n));
                foreach (IacParser.Reply r in replies)
                {
                    await _stream
                        .WriteAsync(new byte[3] { 255, r.ResponseCommand, r.Option }, ct)
                        .ConfigureAwait(continueOnCapturedContext: false);
                    Negotiated?.Invoke(this, new TelnetNegotiation(r.PeerCommand, r.Option, r.ResponseCommand));
                }

                if (text.Length != 0)
                {
                    TextReceived?.Invoke(this, Encoding.GetString(text));
                }
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (IOException)
        {
        }
        finally
        {
            Disconnected?.Invoke(this, EventArgs.Empty);
        }
    }

    public async Task SendAsync(string text, CancellationToken ct = default(CancellationToken))
    {
        if (_stream == null)
        {
            throw new InvalidOperationException("Not connected.");
        }

        byte[] raw = Encoding.GetBytes(text);
        List<byte> outp = new List<byte>(raw.Length);
        byte[] array = raw;
        foreach (byte b in array)
        {
            outp.Add(b);
            if (b == byte.MaxValue)
            {
                outp.Add(byte.MaxValue);
            }
        }

        await _stream.WriteAsync(outp.ToArray(), ct).ConfigureAwait(continueOnCapturedContext: false);
    }

    public Task SendLineAsync(string line, CancellationToken ct = default(CancellationToken))
    {
        return SendAsync(line + "\r\n", ct);
    }

    public void Dispose()
    {
        _stream?.Dispose();
        _client.Dispose();
    }
}
