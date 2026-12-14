using System.Net.Security;
using System.Net.Sockets;
using System.Text;

namespace XUI.Net;

public sealed class XImap : IDisposable
{
    private TcpClient? _client;

    private Stream? _stream;

    private StreamReader? _reader;

    private int _tag;

    public async Task ConnectAsync(
        string host,
        int port = 993,
        bool implicitTls = true,
        int timeoutMs = 15000,
        CancellationToken ct = default(CancellationToken))
    {
        _client = new TcpClient();
        using CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(ct);
        linked.CancelAfter(timeoutMs);
        await _client.ConnectAsync(host, port, linked.Token).ConfigureAwait(continueOnCapturedContext: false);
        _stream = _client.GetStream();
        if (implicitTls)
        {
            SslStream ssl = new SslStream(_stream, leaveInnerStreamOpen: false);
            await ssl.AuthenticateAsClientAsync(new SslClientAuthenticationOptions
            {
                TargetHost = host
            }, ct).ConfigureAwait(continueOnCapturedContext: false);
            _stream = ssl;
        }

        _reader = new StreamReader(_stream, Encoding.UTF8);
        await _reader.ReadLineAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
    }

    public string NextTag()
    {
        int num = ++_tag;
        return "A" + num.ToString("D4");
    }

    public Task<ImapResult> LoginAsync(string user, string pass, CancellationToken ct = default(CancellationToken))
    {
        return CommandAsync("LOGIN " + Quote(user) + " " + Quote(pass), ct);
    }

    public async Task<(ImapResult Result, int Exists)> SelectAsync(string mailbox, CancellationToken ct = default(CancellationToken))
    {
        ImapResult r = await CommandAsync("SELECT " + Quote(mailbox), ct).ConfigureAwait(continueOnCapturedContext: false);
        return (Result: r, Exists: ParseExists(r.Untagged));
    }

    public Task<ImapResult> ListAsync(string reference = "", string pattern = "*", CancellationToken ct = default(CancellationToken))
    {
        return CommandAsync("LIST " + Quote(reference) + " " + Quote(pattern), ct);
    }

    public async Task<List<int>> SearchAsync(string criteria, CancellationToken ct = default(CancellationToken))
    {
        return ParseSearch((await CommandAsync("SEARCH " + criteria, ct).ConfigureAwait(continueOnCapturedContext: false)).Untagged);
    }

    public Task<ImapResult> FetchAsync(string sequence, string items, CancellationToken ct = default(CancellationToken))
    {
        return CommandAsync("FETCH " + sequence + " " + items, ct);
    }

    public Task<ImapResult> LogoutAsync(CancellationToken ct = default(CancellationToken))
    {
        return CommandAsync("LOGOUT", ct);
    }

    public static int ParseExists(IReadOnlyList<string> untagged)
    {
        foreach (string item in untagged)
        {
            string[] array = item.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (array.Length >= 3
                && array[0] == "*"
                && array[2].Equals("EXISTS", StringComparison.OrdinalIgnoreCase)
                && int.TryParse(array[1], out var result))
            {
                return result;
            }
        }

        return 0;
    }

    public static List<int> ParseSearch(IReadOnlyList<string> untagged)
    {
        List<int> list = new List<int>();
        foreach (string item in untagged)
        {
            string[] array = item.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (array.Length < 2 || !(array[0] == "*") || !array[1].Equals("SEARCH", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            for (int i = 2; i < array.Length; i++)
            {
                if (int.TryParse(array[i], out var result))
                {
                    list.Add(result);
                }
            }
        }

        return list;
    }

    private static string Quote(string s)
    {
        return "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
    }

    private async Task<ImapResult> CommandAsync(string command, CancellationToken ct)
    {
        string tag = NextTag();
        await _stream.WriteAsync(Encoding.UTF8.GetBytes(tag + " " + command + "\r\n"), ct).ConfigureAwait(continueOnCapturedContext: false);
        List<string> untagged = new List<string>();
        string line;
        while (true)
        {
            line = (await _reader
                .ReadLineAsync(ct)
                .ConfigureAwait(continueOnCapturedContext: false)) ?? throw new IOException("IMAP closed.");
            if (line.StartsWith(tag + " ", StringComparison.Ordinal))
            {
                break;
            }

            untagged.Add(line);
        }

        string[] parts = line.Split(' ', 3);
        return new ImapResult(tag, (parts.Length > 1) ? parts[1] : "", (parts.Length > 2) ? parts[2] : "", untagged);
    }

    public void Dispose()
    {
        _reader?.Dispose();
        _stream?.Dispose();
        _client?.Dispose();
    }
}
