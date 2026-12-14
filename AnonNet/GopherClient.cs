using System.Net.Sockets;
using System.Text;

namespace XUI.AnonNet;

/// <summary>
/// Minimal Gopher client (RFC 1436): connects to port 70, sends the selector,
/// reads to EOF, and parses menus (type/display/selector/host/port lines).
/// A "?query" in the URL is sent as a type-7 search term after a TAB.
/// </summary>
public static class GopherClient
{
    private const int MaxBytes = 16 * 1024 * 1024;

    public static async Task<GopherDocument> FetchAsync(string url, CancellationToken ct = default)
    {
        var uri = new Uri(url);
        string host = uri.Host;
        int port = uri.IsDefaultPort ? 70 : uri.Port;
        string selector = Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/'));
        if (uri.Query.Length > 1)
        {
            selector += "\t" + Uri.UnescapeDataString(uri.Query[1..]);
        }

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(20));

        using var client = new TcpClient();
        await client.ConnectAsync(host, port, timeout.Token).ConfigureAwait(false);
        await using var stream = client.GetStream();
        byte[] request = Encoding.ASCII.GetBytes(selector + "\r\n");
        await stream.WriteAsync(request, timeout.Token).ConfigureAwait(false);

        using var ms = new MemoryStream();
        var buffer = new byte[8192];
        int read;
        while ((read = await stream.ReadAsync(buffer, timeout.Token).ConfigureAwait(false)) > 0)
        {
            ms.Write(buffer, 0, read);
            if (ms.Length > MaxBytes)
            {
                break;
            }
        }

        byte[] raw = ms.ToArray();
        return Parse(url, host, port, raw);
    }

    public static GopherDocument Parse(string url, string host, int port, byte[] raw)
    {
        bool binary = raw.Length > 0 && raw.AsSpan(0, Math.Min(1024, raw.Length)).Contains((byte)0);
        if (!binary && raw.Length > 0 && raw[0] is (byte)'9' or (byte)'g' or (byte)'I' or (byte)'s')
        {
            binary = true;
        }

        string text = DecodeText(raw);
        var doc = new GopherDocument
        {
            Url = url,
            Host = host,
            Port = port,
            Text = binary ? "" : text,
            IsBinary = binary,
            RawBytes = raw,
        };
        if (binary)
        {
            return doc;
        }

        foreach (string rawLine in text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
        {
            string line = rawLine;
            if (line == ".")
            {
                break; // end-of-menu terminator
            }

            if (line.Length == 0)
            {
                continue;
            }

            var parts = line.Split('\t');
            if (parts.Length >= 4 && parts[0].Length >= 1)
            {
                char type = parts[0][0];
                string display = parts[0].Length > 1 ? parts[0][1..] : "";
                int entryPort = int.TryParse(parts[3].Trim(), out int p) ? p : 70;
                doc.Entries.Add(new GopherEntry(type, display, parts[1], parts[2], entryPort));
            }
            else
            {
                // Unstructured line (text document or info line).
                doc.Entries.Add(new GopherEntry('i', line, "", host, port));
            }
        }

        return doc;
    }

    private static string DecodeText(byte[] raw)
    {
        try
        {
            return new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true)
                .GetString(raw);
        }
        catch (DecoderFallbackException)
        {
            return Encoding.Latin1.GetString(raw);
        }
    }
}
