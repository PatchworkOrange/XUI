using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Text;

namespace XUI.Net;

public sealed class XSmtp : IDisposable
{
    private TcpClient? _client;

    private Stream? _stream;

    private StreamReader? _reader;

    public async Task<SmtpReply> ConnectAsync(
        string host,
        int port = 587,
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
            _stream = await WrapTlsAsync(host, ct).ConfigureAwait(continueOnCapturedContext: false);
        }

        _reader = new StreamReader(_stream, Encoding.UTF8);
        return await ReadReplyAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
    }

    private async Task<SslStream> WrapTlsAsync(string host, CancellationToken ct)
    {
        SslStream ssl = new SslStream(_stream, leaveInnerStreamOpen: false);
        await ssl.AuthenticateAsClientAsync(new SslClientAuthenticationOptions
        {
            TargetHost = host
        }, ct).ConfigureAwait(continueOnCapturedContext: false);
        return ssl;
    }

    public async Task<SmtpReply> HelloAndAuthAsync(
        string host,
        string? user = null,
        string? pass = null,
        bool startTls = true,
        CancellationToken ct = default(CancellationToken))
    {
        SmtpReply ehlo = await CommandAsync("EHLO " + Dns.GetHostName(), ct).ConfigureAwait(continueOnCapturedContext: false);
        if (startTls
            && ehlo.Text.Contains("STARTTLS", StringComparison.OrdinalIgnoreCase)
            && (await CommandAsync("STARTTLS", ct).ConfigureAwait(continueOnCapturedContext: false)).Ok)
        {
            _stream = await WrapTlsAsync(host, ct).ConfigureAwait(continueOnCapturedContext: false);
            _reader = new StreamReader(_stream, Encoding.UTF8);
            ehlo = await CommandAsync("EHLO " + Dns.GetHostName(), ct).ConfigureAwait(continueOnCapturedContext: false);
        }

        if (!string.IsNullOrEmpty(user))
        {
            return await AuthLoginAsync(user, pass ?? "", ct).ConfigureAwait(continueOnCapturedContext: false);
        }

        return ehlo;
    }

    public async Task<SmtpReply> AuthLoginAsync(string user, string pass, CancellationToken ct = default(CancellationToken))
    {
        await CommandAsync("AUTH LOGIN", ct).ConfigureAwait(continueOnCapturedContext: false);
        await CommandAsync(Convert.ToBase64String(Encoding.UTF8.GetBytes(user)), ct).ConfigureAwait(continueOnCapturedContext: false);
        return await CommandAsync(
            Convert.ToBase64String(Encoding.UTF8.GetBytes(pass)),
            ct).ConfigureAwait(continueOnCapturedContext: false);
    }

    public static string AuthPlainToken(string user, string pass)
    {
        return Convert.ToBase64String(Encoding.UTF8.GetBytes("\0" + user + "\0" + pass));
    }

    public async Task SendAsync(string from, IEnumerable<string> to, string message, CancellationToken ct = default(CancellationToken))
    {
        List<string> rcpts = to.ToList();
        SmtpReply r = await CommandAsync("MAIL FROM:<" + from + ">", ct).ConfigureAwait(continueOnCapturedContext: false);
        if (!r.Ok)
        {
            throw new IOException($"MAIL FROM failed: {r.Code} {r.Text}");
        }

        foreach (string rcpt in rcpts)
        {
            r = await CommandAsync("RCPT TO:<" + rcpt + ">", ct).ConfigureAwait(continueOnCapturedContext: false);
            if (!r.Ok)
            {
                throw new IOException($"RCPT TO {rcpt} failed: {r.Code} {r.Text}");
            }
        }

        r = await CommandAsync("DATA", ct).ConfigureAwait(continueOnCapturedContext: false);
        if (r.Code != 354)
        {
            throw new IOException($"DATA refused: {r.Code} {r.Text}");
        }

        await WriteAsync(XMime.DotStuff(message) + "\r\n.\r\n", ct).ConfigureAwait(continueOnCapturedContext: false);
        r = await ReadReplyAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
        if (!r.Ok)
        {
            throw new IOException($"Message rejected: {r.Code} {r.Text}");
        }
    }

    public async Task QuitAsync(CancellationToken ct = default(CancellationToken))
    {
        try
        {
            await CommandAsync("QUIT", ct).ConfigureAwait(continueOnCapturedContext: false);
        }
        catch
        {
        }
    }

    private async Task<SmtpReply> CommandAsync(string cmd, CancellationToken ct)
    {
        await WriteAsync(cmd + "\r\n", ct).ConfigureAwait(continueOnCapturedContext: false);
        return await ReadReplyAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
    }

    private async Task WriteAsync(string s, CancellationToken ct)
    {
        await _stream.WriteAsync(Encoding.UTF8.GetBytes(s), ct).ConfigureAwait(continueOnCapturedContext: false);
    }

    private async Task<SmtpReply> ReadReplyAsync(CancellationToken ct)
    {
        string line = (await _reader
            .ReadLineAsync(ct)
            .ConfigureAwait(continueOnCapturedContext: false)) ?? throw new IOException("SMTP closed.");
        int code = ParseCode(line);
        while (line.Length >= 4 && line[3] == '-')
        {
            line = (await _reader
                .ReadLineAsync(ct)
                .ConfigureAwait(continueOnCapturedContext: false)) ?? throw new IOException("SMTP closed mid-reply.");
        }

        return new SmtpReply(code, (line.Length > 4) ? line.Substring(4) : "");
    }

    public static int ParseCode(string line)
    {
        int result;
        return (line.Length >= 3 && int.TryParse(line.Substring(0, 3), out result)) ? result : 0;
    }

    public void Dispose()
    {
        _reader?.Dispose();
        _stream?.Dispose();
        _client?.Dispose();
    }
}
