using System.Net;
using System.Text;
using System.Text.Json;

namespace XUI.Net;

public sealed class XChatNode : XSocketBase
{
    private readonly XTcpServer _server = new XTcpServer();

    private readonly List<XTcpClient> _outgoing = new List<XTcpClient>();

    private readonly Dictionary<Guid, StringBuilder> _serverBuffers = new Dictionary<Guid, StringBuilder>();

    private readonly Lock _sync = new Lock();

    private XUdpSocket? _discovery;

    private CancellationTokenSource? _announceCts;

    private static readonly JsonSerializerOptions Json = new JsonSerializerOptions
    {
        IncludeFields = false
    };

    public string Nickname { get; set; } = Environment.UserName;

    public bool IsHosting => _server.IsListening;

    public int Port => _server.IsListening ? _server.Port : 0;

    public int PeerCount
    {
        get
        {
            using (_sync.EnterScope())
            {
                return _server.ClientCount + _outgoing.Count;
            }
        }
    }

    public event EventHandler<XChatMessageEventArgs>? MessageReceived;

    public event EventHandler? PeersChanged;

    public event EventHandler<XPeerDiscoveredEventArgs>? PeerDiscovered;

    public XChatNode()
    {
        _server.ClientConnected += (object? _, XClientEventArgs e) =>
        {
            using (_sync.EnterScope())
            {
                _serverBuffers[e.Client.Id] = new StringBuilder();
            }

            Raise(PeersChanged);
            RaiseLocal(new XChatMessage("", $"A peer joined ({e.Client.RemoteEndPoint}).", ChatMessageKind.Join, DateTimeOffset.Now));
        };
        _server.ClientDisconnected += (object? _, XClientEventArgs e) =>
        {
            using (_sync.EnterScope())
            {
                _serverBuffers.Remove(e.Client.Id);
            }

            Raise(PeersChanged);
            RaiseLocal(new XChatMessage("", "A peer left.", ChatMessageKind.Leave, DateTimeOffset.Now));
        };
        _server.DataReceived += (object? _, XServerDataEventArgs e) =>
        {
            FeedServer(e.Client, e.Data);
        };
    }

    public void Host(int port = 0)
    {
        _server.SynchronizingObject = SynchronizingObject;
        _server.Start(port);
    }

    public async Task ConnectAsync(string host, int port, CancellationToken ct = default(CancellationToken))
    {
        XTcpClient client = new XTcpClient
        {
            LineMode = true,
            SynchronizingObject = SynchronizingObject
        };
        client.LineReceived += (object? _, XLineEventArgs e) =>
        {
            HandleLine(e.Line, null);
        };
        client.Disconnected += (object? _, EventArgs _) =>
        {
            using (_sync.EnterScope())
            {
                _outgoing.Remove(client);
            }

            Raise(PeersChanged);
        };
        await client.ConnectAsync(host, port, 10000, ct).ConfigureAwait(continueOnCapturedContext: false);
        using (_sync.EnterScope())
        {
            _outgoing.Add(client);
        }

        Raise(PeersChanged);
    }

    public async Task SendAsync(string text, CancellationToken ct = default(CancellationToken))
    {
        XChatMessage msg = XChatMessage.Say(Nickname, text);
        RaiseLocal(msg);
        await SendToAll(Serialize(msg), null, ct).ConfigureAwait(continueOnCapturedContext: false);
    }

    private async Task SendToAll(string line, Guid? exclude, CancellationToken ct)
    {
        List<XTcpClient> outs;
        List<XServerClient> clients;
        using (_sync.EnterScope())
        {
            outs = _outgoing.ToList();
            clients = _server.Clients.ToList();
        }

        foreach (XServerClient c in clients)
        {
            int num;
            if (exclude.HasValue)
            {
                Guid ex = exclude.GetValueOrDefault();
                num = ((c.Id == ex) ? 1 : 0);
            }
            else
            {
                num = 0;
            }

            if (num == 0)
            {
                try
                {
                    await c.SendLineAsync(line, ct).ConfigureAwait(continueOnCapturedContext: false);
                }
                catch (Exception ex2)
                {
                    Exception x = ex2;
                    RaiseError(x);
                }
            }
        }

        foreach (XTcpClient o in outs)
        {
            try
            {
                await o.SendLineAsync(line, ct).ConfigureAwait(continueOnCapturedContext: false);
            }
            catch (Exception ex3)
            {
                RaiseError(ex3);
            }
        }
    }

    private void FeedServer(XServerClient client, byte[] data)
    {
        StringBuilder value;
        using (_sync.EnterScope())
        {
            _serverBuffers.TryGetValue(client.Id, out value);
        }

        if (value == null)
        {
            return;
        }

        string text;
        lock (value)
        {
            value.Append(Encoding.UTF8.GetString(data));
            text = value.ToString();
        }

        int num;
        while ((num = text.IndexOf('\n')) >= 0)
        {
            string line = text.Substring(0, num).TrimEnd('\r');
            text = text.Substring(num + 1);
            HandleLine(line, client.Id);
        }

        lock (value)
        {
            value.Clear();
            value.Append(text);
        }
    }

    private void HandleLine(string line, Guid? origin)
    {
        if (string.IsNullOrWhiteSpace(line))
        {
            return;
        }

        XChatMessage xChatMessage;
        try
        {
            xChatMessage = JsonSerializer.Deserialize<XChatMessage>(line, Json);
        }
        catch
        {
            return;
        }

        if ((object)xChatMessage == null)
        {
            return;
        }

        RaiseLocal(xChatMessage);
        if (origin.HasValue)
        {
            Guid valueOrDefault = origin.GetValueOrDefault();
            if (IsHosting)
            {
                SendToAll(line, valueOrDefault, CancellationToken.None);
            }
        }
    }

    public void StartDiscovery(int udpPort = 8777, int announceEverySec = 5)
    {
        StopDiscovery();
        _discovery = new XUdpSocket
        {
            EnableBroadcast = true,
            SynchronizingObject = SynchronizingObject
        };
        _discovery.DatagramReceived += (object? _, XDataEventArgs e) =>
        {
            string[] p = e.Text.Split('|');
            if (p.Length == 3 && p[0] == "XCHAT" && int.TryParse(p[2], out var tcp))
            {
                EndPoint remote = e.Remote;
                IPEndPoint ep = remote as IPEndPoint;
                if (ep != null)
                {
                    Marshal(() =>
                    {
                        PeerDiscovered?.Invoke(this, new XPeerDiscoveredEventArgs(p[1], ep.Address, tcp));
                    });
                }
            }
        };
        _discovery.Bind(udpPort);
        _announceCts = new CancellationTokenSource();
        AnnounceLoop(udpPort, announceEverySec, _announceCts.Token);
    }

    public void StopDiscovery()
    {
        try
        {
            _announceCts?.Cancel();
        }
        catch
        {
        }

        _announceCts?.Dispose();
        _announceCts = null;
        _discovery?.Dispose();
        _discovery = null;
    }

    private async Task AnnounceLoop(int udpPort, int everySec, CancellationToken ct)
    {
        XUdpSocket d = default;
        while (!ct.IsCancellationRequested)
        {
            try
            {
                int num;
                if (IsHosting)
                {
                    d = _discovery;
                    num = ((d != null) ? 1 : 0);
                }
                else
                {
                    num = 0;
                }

                if (num != 0)
                {
                    await d
                        .SendAsync($"XCHAT|{Nickname}|{Port}", "255.255.255.255", udpPort, ct)
                        .ConfigureAwait(continueOnCapturedContext: false);
                }

                d = null;
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                RaiseError(ex);
            }

            try
            {
                await Task.Delay(TimeSpan.FromSeconds(everySec), ct).ConfigureAwait(continueOnCapturedContext: false);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    private static string Serialize(XChatMessage m)
    {
        return JsonSerializer.Serialize(m, Json);
    }

    private void RaiseLocal(XChatMessage m)
    {
        Marshal(() =>
        {
            MessageReceived?.Invoke(this, new XChatMessageEventArgs(m));
        });
    }

    private void Raise(EventHandler? h)
    {
        Marshal(() =>
        {
            h?.Invoke(this, EventArgs.Empty);
        });
    }

    public override void Dispose()
    {
        StopDiscovery();
        using (_sync.EnterScope())
        {
            foreach (XTcpClient item in _outgoing)
            {
                item.Dispose();
            }

            _outgoing.Clear();
        }

        _server.Dispose();
    }
}
