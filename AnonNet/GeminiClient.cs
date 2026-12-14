using System.Net.Security;
using System.Net.Sockets;
using System.Text;

namespace XUI.AnonNet;

/// <summary>
/// Minimal Gemini client (gemini://, port 1965, TLS with trust-on-first-use:
/// certificates are accepted as-presented, which is how the protocol is intended
/// to be used — identity is the host name + certificate pinning done by the user).
/// Follows redirects (30–33) up to five hops.
/// </summary>
public static class GeminiClient
{
    private const int MaxBodyBytes = 8 * 1024 * 1024;

    public static Task<GeminiResponse> FetchAsync(string url, CancellationToken ct = default) =>
        FetchAsync(url, depth: 0, ct);

    private static async Task<GeminiResponse> FetchAsync(string url, int depth, CancellationToken ct)
    {
        if (depth > 5)
        {
            throw new InvalidDataException("Gemini redirect loop (more than 5 redirects).");
        }

        var uri = new Uri(url);
        string host = uri.Host;
        int port = uri.IsDefaultPort ? 1965 : uri.Port;

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(20));

        using var client = new TcpClient();
        await client.ConnectAsync(host, port, timeout.Token).ConfigureAwait(false);
        using var ssl = new SslStream(client.GetStream(), leaveInnerStreamOpen: false,
            (_, _, _, _) => true);
        await ssl.AuthenticateAsClientAsync(new SslClientAuthenticationOptions { TargetHost = host }, timeout.Token)
            .ConfigureAwait(false);

        string request = uri.AbsoluteUri + "\r\n";
        if (Encoding.UTF8.GetByteCount(request) > 1024)
        {
            throw new InvalidDataException("Gemini URL exceeds the 1024-byte request limit.");
        }

        byte[] requestBytes = Encoding.UTF8.GetBytes(request);
        await ssl.WriteAsync(requestBytes, timeout.Token).ConfigureAwait(false);

        string header = await ReadHeaderLineAsync(ssl, timeout.Token).ConfigureAwait(false);
        var parts = header.Split(' ', 2);
        if (parts.Length == 0 || !int.TryParse(parts[0], out int status))
        {
            throw new InvalidDataException($"Malformed Gemini response header: '{header}'.");
        }

        string meta = parts.Length > 1 ? parts[1].Trim() : "";

        if (status is >= 30 and <= 33)
        {
            string next = new Uri(uri, meta).AbsoluteUri;
            return await FetchAsync(next, depth + 1, ct).ConfigureAwait(false);
        }

        byte[] body = status == 20
            ? await ReadToEndAsync(ssl, timeout.Token).ConfigureAwait(false)
            : [];
        string mime = meta.Split(';')[0].Trim().ToLowerInvariant();
        string text = "";
        if (body.Length > 0 && mime.StartsWith("text/", StringComparison.Ordinal))
        {
            Encoding encoding = Encoding.UTF8;
            foreach (string param in meta.Split(';').Skip(1))
            {
                string trimmed = param.Trim();
                if (trimmed.StartsWith("charset=", StringComparison.OrdinalIgnoreCase)
                    && Encoding.GetEncoding(trimmed["charset=".Length..].Trim('"')) is { } enc)
                {
                    encoding = enc;
                }
            }

            text = encoding.GetString(body);
        }

        return new GeminiResponse(uri.AbsoluteUri, status, meta, text, body);
    }

    private static async Task<string> ReadHeaderLineAsync(SslStream ssl, CancellationToken ct)
    {
        var bytes = new List<byte>();
        var one = new byte[1];
        while (bytes.Count <= 1024)
        {
            int read = await ssl.ReadAsync(one, ct).ConfigureAwait(false);
            if (read <= 0)
            {
                break;
            }

            if (one[0] == (byte)'\n')
            {
                break;
            }

            if (one[0] != (byte)'\r')
            {
                bytes.Add(one[0]);
            }
        }

        return Encoding.ASCII.GetString(bytes.ToArray());
    }

    private static async Task<byte[]> ReadToEndAsync(SslStream ssl, CancellationToken ct)
    {
        using var ms = new MemoryStream();
        var buffer = new byte[8192];
        int read;
        while ((read = await ssl.ReadAsync(buffer, ct).ConfigureAwait(false)) > 0)
        {
            ms.Write(buffer, 0, read);
            if (ms.Length > MaxBodyBytes)
            {
                break;
            }
        }

        return ms.ToArray();
    }
}
