using System.Net;
using System.Net.Sockets;
using System.Text;

namespace XUI.HttpProxy;

/// <summary>
/// Localhost HTTP debugging proxy: forwards plain-HTTP requests (decoding chunked
/// framing both ways) and tunnels CONNECT byte-for-byte, recording every session.
/// TLS bodies are never inspected (no MITM certificates are generated).
/// Sessions are raised on a worker thread via <see cref="SessionRecorded"/>.
/// </summary>
public sealed partial class HttpProxyServer
{
    private const int MaxHeaderBytes = 64 * 1024;
    private const int MaxBodyCapture = 5 * 1024 * 1024;
    private const int MaxBodyRead = 64 * 1024 * 1024;

    private TcpListener? _listener;
    private CancellationTokenSource? _cts;
    private int _nextId = 1;

    /// <summary>
    /// Optional port to bind (0 = auto-assign; see <see cref="ListeningPort"/>).
    /// </summary>
    public int Port { get; init; } = 8888;

    /// <summary>
    /// Actual bound port while running.
    /// </summary>
    public int ListeningPort
 { get; private set; }

    public bool IsRunning
 { get; private set; }

    /// <summary>
    /// When false, traffic still flows but sessions are not recorded.
    /// </summary>
    public bool CaptureEnabled { get; set; } = true;

    public event Action<HttpSessionRecord>? SessionRecorded;

    public void Start()
    {
        if (IsRunning)
        {
            return;
        }

        _cts = new CancellationTokenSource();
        _listener = new TcpListener(IPAddress.Loopback, Port);
        _listener.Start();
        ListeningPort = ((IPEndPoint)_listener.LocalEndpoint).Port;
        IsRunning = true;
        _ = AcceptLoopAsync(_cts.Token);
    }

    public void Stop()
    {
        _cts?.Cancel();
        _listener?.Stop();
        _listener = null;
        IsRunning = false;
    }

    private async Task AcceptLoopAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            TcpClient client;
            try
            {
                client = await _listener!.AcceptTcpClientAsync(ct).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is OperationCanceledException or SocketException or ObjectDisposedException)
            {
                break;
            }

            _ = Task.Run(() => HandleClientAsync(client, ct), ct);
        }
    }

    private async Task HandleClientAsync(TcpClient client, CancellationToken ct)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        int id = Interlocked.Increment(ref _nextId);
        try
        {
            using (client)
            {
                var stream = client.GetStream();
                var buffered = new BufferedReader(stream);
                string? requestLine = await buffered.ReadLineAsync(ct).ConfigureAwait(false);
                if (string.IsNullOrEmpty(requestLine))
                {
                    return;
                }

                var requestHeaders = await ReadHeadersAsync(buffered, ct).ConfigureAwait(false);
                if (requestHeaders == null)
                {
                    return;
                }

                var parts = requestLine.Split(' ');
                if (parts.Length < 3)
                {
                    return;
                }

                string method = parts[0].ToUpperInvariant();
                string target = parts[1];
                string version = parts[2];

                if (method == "CONNECT")
                {
                    await HandleConnectAsync(stream, target, ct).ConfigureAwait(false);
                    Record(new HttpSessionRecord
                    {
                        Id = id,
                        Timestamp = DateTimeOffset.Now,
                        Method = "CONNECT",
                        Url = "https://" + target + "/",
                        ProtocolVersion = version,
                        RequestHeaders = requestHeaders,
                        ResponseStatusCode = 200,
                        ResponseStatusDescription = "Connection Established",
                        DurationMs = stopwatch.ElapsedMilliseconds,
                        IsHttpsTunnel = true,
                        Note = "TLS tunnel — payload is encrypted and not captured.",
                    });
                    return;
                }

                await HandleHttpAsync(stream, buffered, method, target, version, requestHeaders, id, stopwatch, ct)
                    .ConfigureAwait(false);
            }
        }
        catch (Exception)
        {
            // Per-connection failures must never take the listener down.
        }
    }

    private async Task HandleConnectAsync(NetworkStream clientStream, string authority, CancellationToken ct)
    {
        string host = authority;
        int port = 443;
        int colon = authority.LastIndexOf(':');
        if (colon > 0 && int.TryParse(authority[(colon + 1)..], out int parsed))
        {
            host = authority[..colon];
            port = parsed;
        }

        using var origin = new TcpClient();
        await origin.ConnectAsync(host, port, ct).ConfigureAwait(false);
        var originStream = origin.GetStream();
        await clientStream.WriteAsync(
            Encoding.ASCII.GetBytes("HTTP/1.1 200 Connection Established\r\n\r\n"), ct).ConfigureAwait(false);

        var toOrigin = clientStream.CopyToAsync(originStream, ct);
        var toClient = originStream.CopyToAsync(clientStream, ct);
        await Task.WhenAny(toOrigin, toClient).ConfigureAwait(false);
    }

    private async Task HandleHttpAsync(
        NetworkStream clientStream, BufferedReader buffered,
        string method, string target, string version,
        List<(string, string)> requestHeaders,
        int id, System.Diagnostics.Stopwatch stopwatch, CancellationToken ct)
    {
        // Resolve target host/port/path from absolute URI or Host header.
        string hostHeader = HeaderValue(requestHeaders, "Host") ?? "";
        string host = hostHeader;
        int port = 80;
        string path = target;
        if (Uri.TryCreate(target, UriKind.Absolute, out var uri) && uri.Host.Length > 0)
        {
            host = uri.Host;
            port = uri.Port > 0 ? uri.Port : (uri.Scheme == "https" ? 443 : 80);
            path = uri.PathAndQuery;
            if (uri.Scheme.Equals("https", StringComparison.OrdinalIgnoreCase))
            {
                await WriteSimpleResponseAsync(clientStream, 502, "HTTPS requires CONNECT", ct).ConfigureAwait(false);
                return;
            }
        }
        else
        {
            int colon = hostHeader.LastIndexOf(':');
            if (colon > 0 && int.TryParse(hostHeader[(colon + 1)..], out int parsedPort))
            {
                host = hostHeader[..colon];
                port = parsedPort;
            }
        }

        string url = $"http://{host}:{port}{path}";

        byte[] requestBody;
        string? framingError;
        try
        {
            requestBody = await ReadBodyAsync(buffered, requestHeaders, ct, isRequest: true).ConfigureAwait(false);
            framingError = null;
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException)
        {
            requestBody = [];
            framingError = ex.Message;
        }

        using var origin = new TcpClient();
        try
        {
            await origin.ConnectAsync(host, port, ct).ConfigureAwait(false);
        }
        catch (Exception)
        {
            await WriteSimpleResponseAsync(clientStream, 502, "Bad Gateway (cannot reach origin)", ct).ConfigureAwait(false);
            Record(new HttpSessionRecord
            {
                Id = id,
                Timestamp = DateTimeOffset.Now,
                Method = method,
                Url = url,
                ProtocolVersion = version,
                RequestHeaders = requestHeaders,
                RequestBody = Capture(requestBody),
                ResponseStatusCode = 502,
                ResponseStatusDescription = "Bad Gateway",
                DurationMs = stopwatch.ElapsedMilliseconds,
                Note = framingError ?? "Origin unreachable",
            });
            return;
        }

        var originStream = origin.GetStream();
        var forwardHeaders = requestHeaders
            .Where(h => !h.Item1.Equals("Proxy-Connection", StringComparison.OrdinalIgnoreCase) &&
                        !h.Item1.Equals("Connection", StringComparison.OrdinalIgnoreCase) &&
                        !h.Item1.Equals("Content-Length", StringComparison.OrdinalIgnoreCase) &&
                        !h.Item1.Equals("Transfer-Encoding", StringComparison.OrdinalIgnoreCase))
            .ToList();
        if (!forwardHeaders.Any(h => h.Item1.Equals("Host", StringComparison.OrdinalIgnoreCase)))
        {
            forwardHeaders.Insert(0, ("Host", host));
        }

        forwardHeaders.Add(("Content-Length", requestBody.Length.ToString()));
        forwardHeaders.Add(("Connection", "close"));

        var requestHead = new StringBuilder();
        requestHead.Append($"{method} {path} {version}\r\n");
        foreach (var (name, value) in forwardHeaders)
        {
            requestHead.Append($"{name}: {value}\r\n");
        }

        requestHead.Append("\r\n");
        await originStream.WriteAsync(Encoding.ASCII.GetBytes(requestHead.ToString()), ct).ConfigureAwait(false);
        if (requestBody.Length > 0)
        {
            await originStream.WriteAsync(requestBody, ct).ConfigureAwait(false);
        }

        var originBuffered = new BufferedReader(originStream);
        string? statusLine = await originBuffered.ReadLineAsync(ct).ConfigureAwait(false);
        if (string.IsNullOrEmpty(statusLine))
        {
            return;
        }

        var responseHeaders = await ReadHeadersAsync(originBuffered, ct).ConfigureAwait(false) ?? [];
        byte[] responseBody = await ReadBodyAsync(originBuffered, responseHeaders, ct).ConfigureAwait(false);

        var (code, description) = ParseStatusLine(statusLine);
        var relayHeaders = responseHeaders
            .Where(h => !h.Item1.Equals("Connection", StringComparison.OrdinalIgnoreCase) &&
                        !h.Item1.Equals("Transfer-Encoding", StringComparison.OrdinalIgnoreCase) &&
                        !h.Item1.Equals("Content-Length", StringComparison.OrdinalIgnoreCase))
            .ToList();
        relayHeaders.Add(("Content-Length", responseBody.Length.ToString()));
        relayHeaders.Add(("Connection", "close"));

        var responseHead = new StringBuilder();
        responseHead.Append(statusLine).Append("\r\n");
        foreach (var (name, value) in relayHeaders)
        {
            responseHead.Append($"{name}: {value}\r\n");
        }

        responseHead.Append("\r\n");
        await clientStream.WriteAsync(Encoding.ASCII.GetBytes(responseHead.ToString()), ct).ConfigureAwait(false);
        if (responseBody.Length > 0)
        {
            await clientStream.WriteAsync(responseBody, ct).ConfigureAwait(false);
        }

        Record(new HttpSessionRecord
        {
            Id = id,
            Timestamp = DateTimeOffset.Now,
            Method = method,
            Url = url,
            ProtocolVersion = version,
            RequestHeaders = requestHeaders,
            RequestBody = Capture(requestBody),
            ResponseStatusCode = code,
            ResponseStatusDescription = description,
            ResponseHeaders = responseHeaders,
            ResponseBody = Capture(responseBody),
            DurationMs = stopwatch.ElapsedMilliseconds,
            RequestBytes = requestBody.Length,
            ResponseBytes = responseBody.Length,
            Note = framingError,
        });
    }

    private void Record(HttpSessionRecord record)
    {
        if (!CaptureEnabled)
        {
            return;
        }

        SessionRecorded?.Invoke(record);
    }

    private static byte[] Capture(byte[] body) =>
        body.Length <= MaxBodyCapture ? body : body.AsSpan(0, MaxBodyCapture).ToArray();

    private static string? HeaderValue(List<(string, string)> headers, string name) =>
        headers.FirstOrDefault(h => h.Item1.Equals(name, StringComparison.OrdinalIgnoreCase)).Item2;

    private static (int Code, string Description) ParseStatusLine(string statusLine)
    {
        var parts = statusLine.Split(' ', 3);
        int code = parts.Length >= 2 && int.TryParse(parts[1], out int c) ? c : 0;
        string desc = parts.Length >= 3 ? parts[2] : "";
        return (code, desc);
    }

    private static async Task WriteSimpleResponseAsync(NetworkStream stream, int code, string phrase, CancellationToken ct)
    {
        byte[] body = Encoding.ASCII.GetBytes(phrase);
        string head = $"HTTP/1.1 {code} {phrase}\r\nContent-Length: {body.Length}\r\nConnection: close\r\n\r\n";
        await stream.WriteAsync(Encoding.ASCII.GetBytes(head), ct).ConfigureAwait(false);
        await stream.WriteAsync(body, ct).ConfigureAwait(false);
    }

    private static async Task<List<(string, string)>?> ReadHeadersAsync(BufferedReader buffered, CancellationToken ct)
    {
        var headers = new List<(string, string)>();
        while (true)
        {
            string? line = await buffered.ReadLineAsync(ct).ConfigureAwait(false);
            if (line == null)
            {
                return null;
            }

            if (line.Length == 0)
            {
                break;
            }

            int colon = line.IndexOf(':');
            if (colon > 0)
            {
                headers.Add((line[..colon].Trim(), line[(colon + 1)..].Trim()));
            }
        }

        return headers;
    }

    private static async Task<byte[]> ReadBodyAsync(
        BufferedReader buffered,
        List<(string, string)> headers,
        CancellationToken ct,
        bool isRequest = false)
    {
        string? transferEncoding = HeaderValue(headers, "Transfer-Encoding");
        if (transferEncoding?.Contains("chunked", StringComparison.OrdinalIgnoreCase) == true)
        {
            return await ReadChunkedAsync(buffered, ct).ConfigureAwait(false);
        }

        string? contentLength = HeaderValue(headers, "Content-Length");
        if (contentLength != null && long.TryParse(contentLength, out long length) && length >= 0)
        {
            using var ms = new MemoryStream();
            long remaining = length;
            var chunk = new byte[81920];
            while (remaining > 0)
            {
                int want = (int)Math.Min(chunk.Length, remaining);
                int n = await buffered.ReadAsync(chunk.AsMemory(0, want), ct).ConfigureAwait(false);
                if (n <= 0)
                {
                    break;
                }

                ms.Write(chunk, 0, n);
                remaining -= n;
                if (ms.Length > MaxBodyRead)
                {
                    break;
                }
            }

            return ms.ToArray();
        }

        // Requests without framing headers have no body (never wait for close).
        if (isRequest)
        {
            return [];
        }

        // Responses without framing: read until close (bounded).
        using var ms2 = new MemoryStream();
        var buf = new byte[81920];
        int read;
        while ((read = await buffered.ReadAsync(buf.AsMemory(), ct).ConfigureAwait(false)) > 0)
        {
            ms2.Write(buf, 0, read);
            if (ms2.Length > MaxBodyRead)
            {
                break;
            }
        }

        return ms2.ToArray();
    }

    private static async Task<byte[]> ReadChunkedAsync(BufferedReader buffered, CancellationToken ct)
    {
        using var ms = new MemoryStream();
        while (true)
        {
            string? sizeLine = await buffered.ReadLineAsync(ct).ConfigureAwait(false);
            if (string.IsNullOrEmpty(sizeLine))
            {
                break;
            }

            int semi = sizeLine.IndexOf(';');
            string hex = (semi >= 0 ? sizeLine[..semi] : sizeLine).Trim();
            if (!int.TryParse(hex, System.Globalization.NumberStyles.HexNumber, null, out int size) || size < 0)
            {
                throw new InvalidDataException($"Bad chunk size line: {sizeLine}");
            }

            if (size == 0)
            {
                // Consume trailers until empty line.
                while (true)
                {
                    string? trailer = await buffered.ReadLineAsync(ct).ConfigureAwait(false);
                    if (string.IsNullOrEmpty(trailer))
                    {
                        break;
                    }
                }

                break;
            }

            var chunk = new byte[Math.Min(size, 81920)];
            int remaining = size;
            while (remaining > 0)
            {
                int want = (int)Math.Min(chunk.Length, remaining);
                int n = await buffered.ReadAsync(chunk.AsMemory(0, want), ct).ConfigureAwait(false);
                if (n <= 0)
                {
                    break;
                }

                ms.Write(chunk, 0, n);
                remaining -= n;
                if (ms.Length > MaxBodyRead)
                {
                    break;
                }
            }

            // Consume trailing CRLF after the chunk data.
            await buffered.ReadLineAsync(ct).ConfigureAwait(false);
            if (ms.Length > MaxBodyRead)
            {
                break;
            }
        }

        return ms.ToArray();
    }
}
