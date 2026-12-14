using System.Net;
using System.Net.Sockets;
using System.Text;

namespace XUI.Net;

public sealed class XSocksServer : IDisposable
{
    private readonly TcpListener _listener;

    private CancellationTokenSource? _cts;

    public Func<string, string, bool>? Authenticate
 { get; set; }

    public int Port
 { get; private set; }

    public event EventHandler<string>? Log;

    public XSocksServer(int port = 1080, IPAddress? bind = null)
    {
        _listener = new TcpListener(bind ?? IPAddress.Loopback, port);
    }

    public void Start()
    {
        _listener.Start();
        Port = ((IPEndPoint)_listener.LocalEndpoint).Port;
        _cts = new CancellationTokenSource();
        AcceptLoopAsync(_cts.Token);
        Log?.Invoke(this, $"SOCKS5 server on 127.0.0.1:{Port}");
    }

    private async Task AcceptLoopAsync(CancellationToken ct)
    {
        try
        {
            while (!ct.IsCancellationRequested)
            {
                HandleAsync(await _listener.AcceptTcpClientAsync(ct).ConfigureAwait(continueOnCapturedContext: false), ct);
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (ObjectDisposedException)
        {
        }
    }

    private async Task HandleAsync(TcpClient client, CancellationToken ct)
    {
        TcpClient target = null;
        try
        {
            using (client)
            {
                NetworkStream s = client.GetStream();
                byte[] hdr = await ReadExact(s, 2, ct).ConfigureAwait(continueOnCapturedContext: false);
                if (hdr[0] != 5)
                {
                    return;
                }

                byte[] methods = await ReadExact(s, hdr[1], ct).ConfigureAwait(continueOnCapturedContext: false);
                bool needAuth = Authenticate != null;
                byte method = (byte)(needAuth ? 2 : 0);
                if (Array.IndexOf(methods, method) < 0)
                {
                    await s.WriteAsync(new byte[2] { 5, 255 }, ct).ConfigureAwait(continueOnCapturedContext: false);
                    return;
                }

                await s.WriteAsync(new byte[2] { 5, method }, ct).ConfigureAwait(continueOnCapturedContext: false);
                bool flag = needAuth;
                bool flag2 = flag;
                if (flag2)
                {
                    flag2 = !(await DoAuthAsync(s, ct).ConfigureAwait(continueOnCapturedContext: false));
                }

                if (flag2)
                {
                    await s.WriteAsync(new byte[2] { 1, 1 }, ct).ConfigureAwait(continueOnCapturedContext: false);
                    return;
                }

                byte[] req = await ReadExact(s, 4, ct).ConfigureAwait(continueOnCapturedContext: false);
                if (req[1] != 1)
                {
                    await ReplyAsync(s, 7, ct).ConfigureAwait(continueOnCapturedContext: false);
                    return;
                }

                string host;
                switch (req[3])
                {
                    case 1:
                        host = new IPAddress(await ReadExact(s, 4, ct).ConfigureAwait(continueOnCapturedContext: false)).ToString();
                        break;
                    case 4:
                        host = new IPAddress(await ReadExact(s, 16, ct).ConfigureAwait(continueOnCapturedContext: false)).ToString();
                        break;
                    case 3:
                        {
                            byte[] len = await ReadExact(s, 1, ct).ConfigureAwait(continueOnCapturedContext: false);
                            Encoding aSCII = Encoding.ASCII;
                            host = aSCII.GetString(await ReadExact(s, len[0], ct).ConfigureAwait(continueOnCapturedContext: false));
                            break;
                        }

                    default:
                        await ReplyAsync(s, 8, ct).ConfigureAwait(continueOnCapturedContext: false);
                        return;
                }

                byte[] portB = await ReadExact(s, 2, ct).ConfigureAwait(continueOnCapturedContext: false);
                int port = (portB[0] << 8) | portB[1];
                target = new TcpClient();
                try
                {
                    await target.ConnectAsync(host, port, ct).ConfigureAwait(continueOnCapturedContext: false);
                }
                catch
                {
                    await ReplyAsync(s, 5, ct).ConfigureAwait(continueOnCapturedContext: false);
                    return;
                }

                await ReplyAsync(s, 0, ct).ConfigureAwait(continueOnCapturedContext: false);
                Log?.Invoke(this, $"CONNECT {host}:{port}");
                using (target)
                {
                    NetworkStream t = target.GetStream();
                    await Task.WhenAny(s.CopyToAsync(t, ct), t.CopyToAsync(s, ct)).ConfigureAwait(continueOnCapturedContext: false);
                }
            }
        }
        catch (Exception ex)
        {
            Exception ex2 = ex;
            Log?.Invoke(this, "Session error: " + ex2.Message);
        }
        finally
        {
            target?.Dispose();
        }
    }

    private async Task<bool> DoAuthAsync(NetworkStream s, CancellationToken ct)
    {
        byte[] ver = await ReadExact(s, 2, ct).ConfigureAwait(continueOnCapturedContext: false);
        Encoding uTF = Encoding.UTF8;
        string user = uTF.GetString(await ReadExact(s, ver[1], ct).ConfigureAwait(continueOnCapturedContext: false));
        byte[] plen = await ReadExact(s, 1, ct).ConfigureAwait(continueOnCapturedContext: false);
        Encoding uTF2 = Encoding.UTF8;
        string pass = uTF2.GetString(await ReadExact(s, plen[0], ct).ConfigureAwait(continueOnCapturedContext: false));
        if (Authenticate(user, pass))
        {
            await s.WriteAsync(new byte[2] { 1, 0 }, ct).ConfigureAwait(continueOnCapturedContext: false);
            return true;
        }

        return false;
    }

    private static async Task ReplyAsync(NetworkStream s, byte rep, CancellationToken ct)
    {
        await s.WriteAsync(new byte[10] { 5, rep, 0, 1, 0, 0, 0, 0, 0, 0 }, ct).ConfigureAwait(continueOnCapturedContext: false);
    }

    private static async Task<byte[]> ReadExact(NetworkStream s, int count, CancellationToken ct)
    {
        byte[] buf = new byte[count];
        int n;
        for (int off = 0; off < count; off += n)
        {
            n = await s.ReadAsync(buf.AsMemory(off, count - off), ct).ConfigureAwait(continueOnCapturedContext: false);
            if (n == 0)
            {
                throw new IOException("client closed");
            }
        }

        return buf;
    }

    public void Stop()
    {
        _cts?.Cancel();
        try
        {
            _listener.Stop();
        }
        catch
        {
        }
    }

    public void Dispose()
    {
        Stop();
        _cts?.Dispose();
    }
}
