namespace XUI.AnonNet;

/// <summary>
/// How a network's traffic reaches the browser engine.
/// </summary>
public enum AnonNetworkKind
{
    /// <summary>
    /// Normal direct connection (clearnet, or a mesh that routes at IP level).
    /// </summary>
    Direct,
    /// <summary>
    /// HTTP-forward-proxy endpoint on loopback (e.g. I2P's 127.0.0.1:4444).
    /// </summary>
    ProxyHttp,
    /// <summary>
    /// SOCKS5 endpoint on loopback (e.g. Tor).
    /// </summary>
    ProxySocks5,
    /// <summary>
    /// Local HTTP gateway that serves the network (Freenet, ZeroNet, IPFS).
    /// </summary>
    GatewayHttp,
    /// <summary>
    /// Overlay mesh reached directly over its own addresses (Yggdrasil, Lokinet TUN).
    /// </summary>
    DirectNetwork,
    /// <summary>
    /// Protocol spoken natively by the browser (Gopher, Gemini) — no daemon needed.
    /// </summary>
    NativeProtocol,
}
