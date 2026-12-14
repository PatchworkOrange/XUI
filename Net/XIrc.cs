using System.Net.Sockets;
using System.Text;

namespace XUI.Net;

public sealed class XIrc : IDisposable
{
    private readonly TcpClient _client = new TcpClient();

    private NetworkStream? _stream;

    private StreamReader? _reader;

    public string Nick { get; private set; } = "X";

    public bool IsConnected => _client.Connected;

    public event EventHandler<IrcMessage>? MessageReceived;

    public event EventHandler<IrcChatEventArgs>? ChatReceived;

    public event EventHandler<string>? Registered;

    public event EventHandler? Disconnected;

    public async Task ConnectAsync(
        string host,
        int port,
        string nick,
        string? user = null,
        string? realName = null,
        string? password = null,
        int timeoutMs = 15000,
        CancellationToken ct = default(CancellationToken))
    {
        Nick = nick;
        using CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(ct);
        linked.CancelAfter(timeoutMs);
        await _client.ConnectAsync(host, port, linked.Token).ConfigureAwait(continueOnCapturedContext: false);
        _stream = _client.GetStream();
        _reader = new StreamReader(_stream, Encoding.UTF8);
        Task.Run(() => ReceiveLoopAsync(ct), ct);
        if (!string.IsNullOrEmpty(password))
        {
            await SendRawAsync("PASS " + password, ct).ConfigureAwait(continueOnCapturedContext: false);
        }

        await SendRawAsync("NICK " + nick, ct).ConfigureAwait(continueOnCapturedContext: false);
        await SendRawAsync("USER " + (user ?? nick) + " 0 * :" + (realName ?? nick), ct).ConfigureAwait(continueOnCapturedContext: false);
    }

    private async Task ReceiveLoopAsync(CancellationToken ct)
    {
        try
        {
            while (true)
            {
                string text;
                string line = (text = await _reader.ReadLineAsync(ct).ConfigureAwait(continueOnCapturedContext: false));
                string text2 = text;
                if (text2 == null)
                {
                    break;
                }

                IrcMessage msg = Parse(line);
                MessageReceived?.Invoke(this, msg);
                switch (msg.Command)
                {
                    case "PING":
                        await SendRawAsync("PONG :" + msg.Trailing, ct).ConfigureAwait(continueOnCapturedContext: false);
                        break;
                    case "001":
                        Registered?.Invoke(this, msg.Trailing);
                        break;
                    case "PRIVMSG":
                    case "NOTICE":
                        if (msg.Parameters.Count >= 2)
                        {
                            var (text3, isAction) = UnwrapCtcp(msg.Parameters[1]);
                            ChatReceived?.Invoke(
                                this,
                                new IrcChatEventArgs(
                                    msg.Nick ?? msg.Prefix ?? "",
                                    msg.Parameters[0],
                                    text3,
                                    msg.Command == "NOTICE",
                                    isAction));
                        }

                        break;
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

    public static IrcMessage Parse(string line)
    {
        int num = 0;
        string prefix = null;
        if (num < line.Length && line[num] == '@')
        {
            int num2 = line.IndexOf(' ', num);
            num = ((num2 < 0) ? line.Length : (num2 + 1));
        }

        if (num < line.Length && line[num] == ':')
        {
            int num3 = line.IndexOf(' ', num);
            int num4 = num + 1;
            prefix = line.Substring(num4, ((num3 < 0) ? line.Length : num3) - num4);
            num = ((num3 < 0) ? line.Length : (num3 + 1));
        }

        List<string> list = new List<string>();
        string command = "";
        bool flag = false;
        while (num < line.Length)
        {
            if (line[num] == ':')
            {
                list.Add(line.Substring(num + 1));
                break;
            }

            int num5 = line.IndexOf(' ', num);
            int num4 = num;
            string text = line.Substring(num4, ((num5 < 0) ? line.Length : num5) - num4);
            if (!flag)
            {
                command = text;
                flag = true;
            }
            else if (text.Length > 0)
            {
                list.Add(text);
            }

            num = ((num5 < 0) ? line.Length : (num5 + 1));
        }

        return new IrcMessage(prefix, command, list);
    }

    public static (string Text, bool IsAction) UnwrapCtcp(string text)
    {
        if (text.Length >= 2 && text[0] == '\u0001')
        {
            if (text[text.Length - 1] == '\u0001')
            {
                string text2 = text.Substring(1, text.Length - 1 - 1);
                if (text2.StartsWith("ACTION ", StringComparison.Ordinal))
                {
                    return (Text: text2.Substring("ACTION ".Length), IsAction: true);
                }

                return (Text: text2, IsAction: false);
            }
        }

        return (Text: text, IsAction: false);
    }

    public static string MakeAction(string text)
    {
        return "\u0001ACTION " + text + "\u0001";
    }

    public async Task SendRawAsync(string line, CancellationToken ct = default(CancellationToken))
    {
        if (_stream == null)
        {
            throw new InvalidOperationException("Not connected.");
        }

        await _stream.WriteAsync(Encoding.UTF8.GetBytes(line + "\r\n"), ct).ConfigureAwait(continueOnCapturedContext: false);
    }

    public Task JoinAsync(string channel, CancellationToken ct = default(CancellationToken))
    {
        return SendRawAsync("JOIN " + channel, ct);
    }

    public Task PartAsync(string channel, CancellationToken ct = default(CancellationToken))
    {
        return SendRawAsync("PART " + channel, ct);
    }

    public Task SayAsync(string target, string text, CancellationToken ct = default(CancellationToken))
    {
        return SendRawAsync("PRIVMSG " + target + " :" + text, ct);
    }

    public Task ActAsync(string target, string text, CancellationToken ct = default(CancellationToken))
    {
        return SendRawAsync("PRIVMSG " + target + " :" + MakeAction(text), ct);
    }

    public Task NoticeAsync(string target, string text, CancellationToken ct = default(CancellationToken))
    {
        return SendRawAsync("NOTICE " + target + " :" + text, ct);
    }

    public async Task QuitAsync(string reason = "", CancellationToken ct = default(CancellationToken))
    {
        try
        {
            if (IsConnected)
            {
                await SendRawAsync("QUIT :" + reason, ct).ConfigureAwait(continueOnCapturedContext: false);
            }
        }
        catch
        {
        }
    }

    public void Dispose()
    {
        _reader?.Dispose();
        _stream?.Dispose();
        _client.Dispose();
    }
}
