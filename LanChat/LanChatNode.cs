using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

namespace XUI.LanChat;

/// <summary>
/// Consent-based LAN chat node: UDP-broadcast presence heartbeats plus a TCP gossip
/// mesh for messages. Group messages flood (deduplicated by GUID); direct messages
/// are addressed by display name and forwarded until they reach their target.
/// No remote-control, file-transfer, or snooping capabilities of any kind.
/// Events fire on thread-pool threads — marshal to UI in subscribers.
/// </summary>
public sealed class LanChatNode : IDisposable
{
    private readonly Dictionary<string, LanPeerInfo> _peers = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _seen = [];
    private readonly object _sync = new();
    private TcpListener? _listener;
    private UdpClient? _discovery;
    private System.Threading.Timer? _heartbeatTimer;
    private CancellationTokenSource? _cts;
    private int _chatPort;

    /// <summary>
    /// Display name announced to the LAN (default: hostname-based).
    /// </summary>
    public string DisplayName { get; set; } = Environment.MachineName;

    /// <summary>
    /// Requested TCP chat port (0 = auto-assign on Start).
    /// </summary>
    public int ChatPort
 { get; init; }

    /// <summary>
    /// UDP discovery port (all nodes must share it; default 47831).
    /// </summary>
    public int DiscoveryPort { get; init; } = 47831;

    /// <summary>
    /// Actual listening chat port after Start.
    /// </summary>
    public int ListeningPort
 { get; private set; }

    public bool IsRunning
 { get; private set; }

    public event Action<LanChatMessage>? MessageReceived;
    public event Action<LanPeerInfo>? PeerUpdated;

    public IReadOnlyList<LanPeerInfo> Peers
    {
        get
        {
            lock (_sync)
            {
                return _peers.Values.OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase).ToList();
            }
        }
    }

    public void Start()
    {
        if (IsRunning)
        {
            return;
        }

        _cts = new CancellationTokenSource();
        _listener = new TcpListener(IPAddress.Any, ChatPort);
        _listener.Start();
        ListeningPort = ((IPEndPoint)_listener.LocalEndpoint).Port;
        _chatPort = ListeningPort;
        IsRunning = true;

        _ = AcceptLoopAsync(_cts.Token);

        try
        {
            _discovery = new UdpClient();
            _discovery.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
            _discovery.ExclusiveAddressUse = false;
            _discovery.Client.Bind(new IPEndPoint(IPAddress.Any, DiscoveryPort));
            _ = DiscoveryLoopAsync(_cts.Token);
        }
        catch (Exception ex) when (ex is SocketException or InvalidOperationException)
        {
            // Discovery is best-effort (e.g. port taken); chat still works via manual peers.
            _discovery = null;
        }

        SendHeartbeat();
        _heartbeatTimer = new System.Threading.Timer(_ => SendHeartbeat(), null, TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(5));
    }

    public void Stop()
    {
        _cts?.Cancel();
        _heartbeatTimer?.Dispose();
        _heartbeatTimer = null;
        _listener?.Stop();
        _listener = null;
        _discovery?.Close();
        _discovery = null;
        IsRunning = false;
    }

    public void Dispose() => Stop();

    // ---------------------------------------------------------------- sending

    public LanChatMessage SendChat(string text) => Send(new LanChatMessage(
        Guid.NewGuid().ToString("N"), DisplayName, text, DateTimeOffset.Now, "chat"));

    public LanChatMessage SendDirect(string toName, string text) => Send(new LanChatMessage(
        Guid.NewGuid().ToString("N"), DisplayName, text, DateTimeOffset.Now, "dm", toName));

    public LanChatMessage ShareInfo(string infoText) => Send(new LanChatMessage(
        Guid.NewGuid().ToString("N"), DisplayName, infoText, DateTimeOffset.Now, "info"));

    private LanChatMessage Send(LanChatMessage message)
    {
        lock (_sync)
        {
            _seen.Add(message.Id);
            if (_seen.Count > 10000)
            {
                _seen.Clear();
            }
        }

        List<LanPeerInfo> targets;
        lock (_sync)
        {
            targets = _peers.Values.ToList();
        }

        foreach (var peer in targets)
        {
            if (message.IsDirect && !string.Equals(peer.Name, message.ToName, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            _ = SendToPeerAsync(peer, message);
        }

        return message;
    }

    private static async Task SendToPeerAsync(LanPeerInfo peer, LanChatMessage message)
    {
        try
        {
            using var client = new TcpClient();
            var connect = client.ConnectAsync(peer.Ip, peer.ChatPort);
            if (await Task.WhenAny(connect, Task.Delay(1500)).ConfigureAwait(false) != connect)
            {
                return;
            }

            await connect.ConfigureAwait(false);
            var stream = client.GetStream();
            byte[] payload = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(message) + "\n");
            await stream.WriteAsync(payload).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is SocketException or IOException or InvalidOperationException)
        {
            // Peer vanished mid-send; heartbeat expiry will prune it.
        }
    }

    /// <summary>
    /// Manually registers a peer (used by tests and the "connect by IP" UI action).
    /// </summary>
    public void AddPeerHint(string name, string ip, int chatPort)
    {
        var peer = new LanPeerInfo(name, ip, chatPort, DateTimeOffset.Now);
        lock (_sync)
        {
            _peers[ip] = peer;
        }

        PeerUpdated?.Invoke(peer);
    }

    // ---------------------------------------------------------------- receiving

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

            _ = Task.Run(() => HandleConnectionAsync(client, ct), ct);
        }
    }

    private async Task HandleConnectionAsync(TcpClient client, CancellationToken ct)
    {
        string? senderIp = (client.Client.RemoteEndPoint as IPEndPoint)?.Address.ToString();
        try
        {
            using (client)
            {
                var stream = client.GetStream();
                using var reader = new StreamReader(stream, Encoding.UTF8, leaveOpen: true);
                string? line;
                while ((line = await reader.ReadLineAsync(ct).ConfigureAwait(false)) != null)
                {
                    LanChatMessage? message;
                    try
                    {
                        message = JsonSerializer.Deserialize<LanChatMessage>(line);
                    }
                    catch (JsonException)
                    {
                        continue;
                    }

                    if (message == null)
                    {
                        continue;
                    }

                    if (!Receive(message, senderIp))
                    {
                        continue;
                    }

                    // Gossip forward to all peers; GUID dedupe terminates loops
                    // (sender-based skipping is unreliable when peers share a host).
                    List<LanPeerInfo> targets;
                    lock (_sync)
                    {
                        targets = _peers.Values.ToList();
                    }

                    foreach (var peer in targets)
                    {
                        _ = SendToPeerAsync(peer, message);
                    }
                }
            }
        }
        catch (Exception ex) when (ex is IOException or SocketException or OperationCanceledException)
        {
            // Connection ended.
        }
    }

    /// <returns>True when the message is new (should be displayed/forwarded).</returns>
    private bool Receive(LanChatMessage message, string? senderIp)
    {
        lock (_sync)
        {
            if (!_seen.Add(message.Id))
            {
                return false;
            }

            if (_seen.Count > 10000)
            {
                _seen.Clear();
            }
        }

        if (message.IsDirect &&
            !string.Equals(message.ToName, DisplayName, StringComparison.OrdinalIgnoreCase))
        {
            // Not for us: forwarded silently by the caller, not raised.
            return true;
        }

        MessageReceived?.Invoke(message);
        return true;
    }

    // ---------------------------------------------------------------- discovery

    private void SendHeartbeat()
    {
        if (_discovery == null || !IsRunning)
        {
            return;
        }

        try
        {
            string payload = $"LANCHAT1|{DisplayName}|{_chatPort}";
            byte[] bytes = Encoding.UTF8.GetBytes(payload);
            _discovery.Send(bytes, bytes.Length, new IPEndPoint(IPAddress.Broadcast, DiscoveryPort));
        }
        catch (Exception ex) when (ex is SocketException or ObjectDisposedException)
        {
            // Best-effort.
        }
    }

    private async Task DiscoveryLoopAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested && _discovery != null)
        {
            UdpReceiveResult result;
            try
            {
                result = await _discovery.ReceiveAsync(ct).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is OperationCanceledException or SocketException or ObjectDisposedException)
            {
                break;
            }

            string text = Encoding.UTF8.GetString(result.Buffer);
            var parts = text.Split('|');
            if (parts.Length != 3 || parts[0] != "LANCHAT1")
            {
                continue;
            }

            string name = parts[1];
            if (!int.TryParse(parts[2], out int chatPort))
            {
                continue;
            }

            string ip = result.RemoteEndPoint.Address.ToString();
            // Ignore our own announcements (same machine, same listen port + name).
            if (chatPort == ListeningPort && string.Equals(name, DisplayName, StringComparison.Ordinal))
            {
                continue;
            }

            var peer = new LanPeerInfo(name, ip, chatPort, DateTimeOffset.Now);
            lock (_sync)
            {
                _peers[ip] = peer;
            }

            PeerUpdated?.Invoke(peer);
        }
    }
}
