using System.Net;
using System.Net.Sockets;
using System.Text;

namespace XUI.Net;

public sealed class XFtp : IDisposable
{
    private TcpClient? _control;

    private StreamReader? _reader;

    private Stream? _ctrlStream;

    public bool UsePassive { get; set; } = true;

    public bool IsConnected => _control?.Connected ?? false;

    public event EventHandler<string>? Log;

    public async Task<XFtpReply> ConnectAsync(
        string host,
        int port = 21,
        int timeoutMs = 15000,
        CancellationToken ct = default(CancellationToken))
    {
        _control = new TcpClient();
        using CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(ct);
        linked.CancelAfter(timeoutMs);
        await _control.ConnectAsync(host, port, linked.Token).ConfigureAwait(continueOnCapturedContext: false);
        _ctrlStream = _control.GetStream();
        _reader = new StreamReader(_ctrlStream, Encoding.UTF8);
        return await ReadReplyAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
    }

    public async Task<XFtpReply> LoginAsync(string user, string pass, CancellationToken ct = default(CancellationToken))
    {
        XFtpReply r = await CommandAsync("USER " + user, ct).ConfigureAwait(continueOnCapturedContext: false);
        if (r.IsIntermediate)
        {
            r = await CommandAsync("PASS " + pass, ct).ConfigureAwait(continueOnCapturedContext: false);
        }

        if (r.IsPositive)
        {
            await CommandAsync("TYPE I", ct).ConfigureAwait(continueOnCapturedContext: false);
        }

        return r;
    }

    public async Task<XFtpReply> CommandAsync(string command, CancellationToken ct = default(CancellationToken))
    {
        if (_ctrlStream == null)
        {
            throw new InvalidOperationException("Not connected.");
        }

        Log?.Invoke(this, command.StartsWith("PASS", StringComparison.OrdinalIgnoreCase) ? "PASS ****" : command);
        byte[] bytes = Encoding.UTF8.GetBytes(command + "\r\n");
        await _ctrlStream.WriteAsync(bytes, ct).ConfigureAwait(continueOnCapturedContext: false);
        return await ReadReplyAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
    }

    private async Task<XFtpReply> ReadReplyAsync(CancellationToken ct)
    {
        string line = (await _reader
            .ReadLineAsync(ct)
            .ConfigureAwait(continueOnCapturedContext: false)) ?? throw new IOException("FTP control connection closed.");
        Log?.Invoke(this, line);
        if (line.Length >= 4 && line[3] == '-')
        {
            string code = line.Substring(0, 3);
            while (true)
            {
                string text;
                string cont = (text = await _reader.ReadLineAsync(ct).ConfigureAwait(continueOnCapturedContext: false));
                string text2 = text;
                if (text2 == null)
                {
                    break;
                }

                Log?.Invoke(this, cont);
                if (cont.Length >= 4 && cont.Substring(0, 3) == code && cont[3] == ' ')
                {
                    line = cont;
                    break;
                }
            }
        }

        return ParseReply(line);
    }

    public static XFtpReply ParseReply(string line)
    {
        if (line.Length >= 3 && int.TryParse(line.Substring(0, 3), out var result))
        {
            return new XFtpReply(result, (line.Length > 4) ? line.Substring(4) : "");
        }

        return new XFtpReply(0, line);
    }

    public static (string Host, int Port) ParsePasv(string text)
    {
        int num = text.IndexOf('(');
        int num2 = text.IndexOf(')');
        if (num < 0 || num2 < 0)
        {
            throw new FormatException("Malformed PASV reply.");
        }

        int num3 = num + 1;
        string[] array = text.Substring(num3, num2 - num3).Split(',');
        if (array.Length != 6)
        {
            throw new FormatException("PASV needs 6 numbers.");
        }

        string item = $"{array[0]}.{array[1]}.{array[2]}.{array[3]}";
        int item2 = (int.Parse(array[4]) << 8) + int.Parse(array[5]);
        return (Host: item, Port: item2);
    }

    public static int ParseEpsv(string text)
    {
        int num = text.IndexOf('(');
        int num2 = text.IndexOf(')');
        if (num < 0 || num2 < 0)
        {
            throw new FormatException("Malformed EPSV reply.");
        }

        int num3 = num + 1;
        string text2 = text.Substring(num3, num2 - num3);
        char separator = text2[0];
        return int.Parse(text2.Split(separator, StringSplitOptions.RemoveEmptyEntries)[^1]);
    }

    private async Task<TcpClient> OpenDataAsync(string controlHost, CancellationToken ct)
    {
        XFtpReply epsv = await CommandAsync("EPSV", ct).ConfigureAwait(continueOnCapturedContext: false);
        if (epsv.Code == 229)
        {
            int port = ParseEpsv(epsv.Text);
            TcpClient c = new TcpClient();
            await c.ConnectAsync(controlHost, port, ct).ConfigureAwait(continueOnCapturedContext: false);
            return c;
        }

        XFtpReply pasv = await CommandAsync("PASV", ct).ConfigureAwait(continueOnCapturedContext: false);
        if (pasv.Code != 227)
        {
            throw new IOException($"Passive mode failed: {pasv.Code} {pasv.Text}");
        }

        (string, int) tuple = ParsePasv(pasv.Text);
        string host = tuple.Item1;
        int p = tuple.Item2;
        TcpClient client = new TcpClient();
        await client.ConnectAsync(host, p, ct).ConfigureAwait(continueOnCapturedContext: false);
        return client;
    }

    public async Task<List<XFtpEntry>> ListAsync(string path = "", CancellationToken ct = default(CancellationToken))
    {
        string host = ((IPEndPoint)_control.Client.RemoteEndPoint).Address.ToString();
        using TcpClient data = await OpenDataAsync(host, ct).ConfigureAwait(continueOnCapturedContext: false);
        XFtpReply r = await CommandAsync(
            string.IsNullOrEmpty(path) ? "LIST" : ("LIST " + path),
            ct).ConfigureAwait(continueOnCapturedContext: false);
        int code = r.Code;
        if (code != 125 && code != 150)
        {
            throw new IOException($"LIST failed: {r.Code} {r.Text}");
        }

        using NetworkStream ds = data.GetStream();
        using StreamReader sr = new StreamReader(ds, Encoding.UTF8);
        string text = await sr.ReadToEndAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
        await ReadReplyAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
        return ParseList(text);
    }

    public static List<XFtpEntry> ParseList(string listing)
    {
        List<XFtpEntry> list = new List<XFtpEntry>();
        string[] array = listing.Split('\n');
        foreach (string text in array)
        {
            string text2 = text.TrimEnd('\r');
            if (text2.Length == 0)
            {
                continue;
            }

            if (text2.Length > 3 && char.IsDigit(text2[0]) && text2.Contains("  "))
            {
                XFtpEntry xFtpEntry = ParseDosLine(text2);
                if ((object)xFtpEntry != null)
                {
                    list.Add(xFtpEntry);
                    continue;
                }
            }

            bool flag;
            switch (text2[0])
            {
                case '-':
                case 'b':
                case 'c':
                case 'd':
                case 'l':
                case 'p':
                case 's':
                    flag = true;
                    break;
                default:
                    flag = false;
                    break;
            }

            if (flag)
            {
                string[] array2 = text2.Split((char[]?)null, 9, StringSplitOptions.RemoveEmptyEntries);
                if (array2.Length >= 9)
                {
                    bool isDirectory = text2[0] == 'd';
                    long.TryParse(array2[4], out var result);
                    string text3 = array2[8];
                    if (text2[0] == 'l')
                    {
                        int num = text3.IndexOf(" -> ", StringComparison.Ordinal);
                        if (num >= 0)
                        {
                            text3 = text3.Substring(0, num);
                        }
                    }

                    if (!(text3 == ".") && !(text3 == ".."))
                    {
                        list.Add(new XFtpEntry(text3, isDirectory, result, text2));
                    }

                    continue;
                }
            }

            list.Add(new XFtpEntry(text2, IsDirectory: false, 0L, text2));
        }

        return list;
    }

    private static XFtpEntry? ParseDosLine(string line)
    {
        string[] array = line.Split((char[]?)null, 4, StringSplitOptions.RemoveEmptyEntries);
        if (array.Length < 4)
        {
            return null;
        }

        bool flag = array[2].Equals("<DIR>", StringComparison.OrdinalIgnoreCase);
        long size;
        if (flag)
        {
            size = 0L;
        }
        else
        {
            size = (long.TryParse(array[2], out var result) ? result : 0);
        }

        return new XFtpEntry(array[3], flag, size, line);
    }

    public async Task DownloadAsync(string remotePath, Stream destination, CancellationToken ct = default(CancellationToken))
    {
        string host = ((IPEndPoint)_control.Client.RemoteEndPoint).Address.ToString();
        using TcpClient data = await OpenDataAsync(host, ct).ConfigureAwait(continueOnCapturedContext: false);
        XFtpReply r = await CommandAsync("RETR " + remotePath, ct).ConfigureAwait(continueOnCapturedContext: false);
        int code = r.Code;
        if (code != 125 && code != 150)
        {
            throw new IOException($"RETR failed: {r.Code} {r.Text}");
        }

        using (NetworkStream ds = data.GetStream())
        {
            await ds.CopyToAsync(destination, ct).ConfigureAwait(continueOnCapturedContext: false);
        }

        await ReadReplyAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
    }

    public async Task UploadAsync(Stream source, string remotePath, CancellationToken ct = default(CancellationToken))
    {
        string host = ((IPEndPoint)_control.Client.RemoteEndPoint).Address.ToString();
        using TcpClient data = await OpenDataAsync(host, ct).ConfigureAwait(continueOnCapturedContext: false);
        XFtpReply r = await CommandAsync("STOR " + remotePath, ct).ConfigureAwait(continueOnCapturedContext: false);
        int code = r.Code;
        if (code != 125 && code != 150)
        {
            throw new IOException($"STOR failed: {r.Code} {r.Text}");
        }

        using (NetworkStream ds = data.GetStream())
        {
            await source.CopyToAsync(ds, ct).ConfigureAwait(continueOnCapturedContext: false);
        }

        await ReadReplyAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
    }

    public Task<XFtpReply> DeleteAsync(string path, CancellationToken ct = default(CancellationToken))
    {
        return CommandAsync("DELE " + path, ct);
    }

    public Task<XFtpReply> MakeDirAsync(string path, CancellationToken ct = default(CancellationToken))
    {
        return CommandAsync("MKD " + path, ct);
    }

    public Task<XFtpReply> RemoveDirAsync(string path, CancellationToken ct = default(CancellationToken))
    {
        return CommandAsync("RMD " + path, ct);
    }

    public Task<XFtpReply> ChangeDirAsync(string path, CancellationToken ct = default(CancellationToken))
    {
        return CommandAsync("CWD " + path, ct);
    }

    public async Task<string> PrintWorkingDirAsync(CancellationToken ct = default(CancellationToken))
    {
        XFtpReply r = await CommandAsync("PWD", ct).ConfigureAwait(continueOnCapturedContext: false);
        int a = r.Text.IndexOf('"');
        int b = r.Text.LastIndexOf('"');
        string result;
        if (a < 0 || b <= a)
        {
            result = r.Text;
        }
        else
        {
            string text = r.Text;
            int num = a + 1;
            result = text.Substring(num, b - num);
        }

        return result;
    }

    public async Task QuitAsync(CancellationToken ct = default(CancellationToken))
    {
        try
        {
            if (IsConnected)
            {
                await CommandAsync("QUIT", ct).ConfigureAwait(continueOnCapturedContext: false);
            }
        }
        catch
        {
        }
    }

    public void Dispose()
    {
        _reader?.Dispose();
        _ctrlStream?.Dispose();
        _control?.Dispose();
    }
}
