using System.Net.Security;
using System.Net.Sockets;
using System.Text;

namespace XUI.Net;

public sealed class XPop3 : IDisposable
{
    private TcpClient? _client;

    private Stream? _stream;

    private StreamReader? _reader;

    public async Task ConnectAsync(
        string host,
        int port = 110,
        bool implicitTls = false,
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

    public async Task<bool> LoginAsync(string user, string pass, CancellationToken ct = default(CancellationToken))
    {
        bool flag = IsOk(await CommandAsync("USER " + user, ct).ConfigureAwait(continueOnCapturedContext: false));
        bool flag2 = flag;
        if (flag2)
        {
            flag2 = IsOk(await CommandAsync("PASS " + pass, ct).ConfigureAwait(continueOnCapturedContext: false));
        }

        return flag2;
    }

    public async Task<(int Count, long Bytes)> StatAsync(CancellationToken ct = default(CancellationToken))
    {
        string[] parts = (await CommandAsync("STAT", ct).ConfigureAwait(continueOnCapturedContext: false)).Split(
            ' ',
            StringSplitOptions.RemoveEmptyEntries);
        return (parts.Length >= 3) ? (Count: int.Parse(parts[1]), Bytes: long.Parse(parts[2])) : (Count: 0, Bytes: 0L);
    }

    public async Task<string> RetrieveAsync(int number, CancellationToken ct = default(CancellationToken))
    {
        await WriteAsync($"RETR {number}\r\n", ct).ConfigureAwait(continueOnCapturedContext: false);
        string status = (await _reader.ReadLineAsync(ct).ConfigureAwait(continueOnCapturedContext: false)) ?? "";
        if (!status.StartsWith('+'))
        {
            throw new IOException("RETR failed: " + status);
        }

        return await ReadMultilineAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
    }

    public Task<string> DeleteAsync(int number, CancellationToken ct = default(CancellationToken))
    {
        return CommandAsync($"DELE {number}", ct);
    }

    public Task<string> QuitAsync(CancellationToken ct = default(CancellationToken))
    {
        return CommandAsync("QUIT", ct);
    }

    public static List<(int Number, long Size)> ParseList(string body)
    {
        List<(int, long)> list = new List<(int, long)>();
        string[] array = body.Split('\n');
        foreach (string text in array)
        {
            string text2 = text.Trim();
            if (text2.Length != 0)
            {
                string[] array2 = text2.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (array2.Length >= 2 && int.TryParse(array2[0], out var result) && long.TryParse(array2[1], out var result2))
                {
                    list.Add((result, result2));
                }
            }
        }

        return list;
    }

    private static bool IsOk(string reply)
    {
        return reply.StartsWith('+');
    }

    private async Task<string> CommandAsync(string cmd, CancellationToken ct)
    {
        await WriteAsync(cmd + "\r\n", ct).ConfigureAwait(continueOnCapturedContext: false);
        return (await _reader.ReadLineAsync(ct).ConfigureAwait(continueOnCapturedContext: false)) ?? "";
    }

    private async Task<string> ReadMultilineAsync(CancellationToken ct)
    {
        StringBuilder sb = new StringBuilder();
        while (true)
        {
            string text;
            string line = (text = await _reader.ReadLineAsync(ct).ConfigureAwait(continueOnCapturedContext: false));
            string text2 = text;
            if (text2 == null || line == ".")
            {
                break;
            }

            sb.AppendLine(line.StartsWith("..") ? line.Substring(1) : line);
        }

        return sb.ToString();
    }

    private async Task WriteAsync(string s, CancellationToken ct)
    {
        await _stream.WriteAsync(Encoding.UTF8.GetBytes(s), ct).ConfigureAwait(continueOnCapturedContext: false);
    }

    public void Dispose()
    {
        _reader?.Dispose();
        _stream?.Dispose();
        _client?.Dispose();
    }
}
