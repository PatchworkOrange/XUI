namespace XUI.AnonNet;

/// <summary>
/// The built-in network catalog: clearnet, Tor, I2P, Hyphanet/Freenet, Yggdrasil,
/// ZeroNet, Lokinet, GNUnet, IPFS, plus natively-spoken Gopher and Gemini.
/// Download locations are resolved to the *current* official release at setup
/// time (see <see cref="LatestReleaseResolver"/>) instead of hard-coding versions.
/// </summary>
public static class AnonNetworkCatalog
{
    public static IReadOnlyList<AnonNetworkDefinition> All
 { get; } =
    [
        new AnonNetworkDefinition
        {
            Id = "clearnet",
            Name = "Clearnet (direct)",
            Description = "Ordinary internet connection, no overlay network.",
            Kind = AnonNetworkKind.Direct,
            DefaultEndpoint = "",
            Resolution = SetupResolution.Builtin,
            Notes = "Always available. This is the identity your ISP sees.",
        },
        new AnonNetworkDefinition
        {
            Id = "tor",
            Name = "Tor",
            Description = "Onion routing network; .onion services and exit traffic.",
            Kind = AnonNetworkKind.ProxySocks5,
            DefaultEndpoint = "socks5://127.0.0.1:9050",
            HostSuffix = ".onion",
            ProbePorts = [9050, 9150],
            ProcessNames = ["tor"],
            InstallDirNames = ["Tor Browser", "Mozilla Tor Browser"],
            ExeNames = ["tor.exe", "firefox.exe"],
            Resolution = SetupResolution.TorDownloadsJson,
            ArtifactKind = SetupArtifactKind.InstallerExe,
            PageUrl = "https://www.torproject.org/download/",
            Notes = "Setup downloads the current Tor Browser (portable) from the Tor Project; run its installer once, " +
                    "then OmniNet drives the bundled tor.exe directly on SOCKS5 9050 (Tor Browser itself uses 9150 — both are detected).",
        },
        new AnonNetworkDefinition
        {
            Id = "i2p",
            Name = "I2P",
            Description = "Garlic-routed anonymizing overlay; .i2p eepsites.",
            Kind = AnonNetworkKind.ProxyHttp,
            DefaultEndpoint = "http://127.0.0.1:4444",
            HostSuffix = ".i2p",
            ProbePorts = [4444, 7657],
            ProcessNames = [],
            InstallDirNames = ["I2P"],
            ExeNames = ["i2prouter.exe", "i2p.exe"],
            Resolution = SetupResolution.I2pDownloadPage,
            ArtifactKind = SetupArtifactKind.InstallerExe,
            PageUrl = "https://geti2p.net/en/download",
            Notes = "Setup fetches the current installer and its SHA-256 from geti2p.net and verifies the download before offering it. " +
                    "The classic installer needs Java 17+; the HTTP proxy is 127.0.0.1:4444 and the router console is :7657.",
        },
        new AnonNetworkDefinition
        {
            Id = "freenet",
            Name = "Freenet (Hyphanet)",
            Description = "Censorship-resistant datastore; freesites addressed by USK/CHK keys.",
            Kind = AnonNetworkKind.GatewayHttp,
            DefaultEndpoint = "http://127.0.0.1:8888",
            ProbePorts = [8888],
            ProcessNames = [],
            InstallDirNames = ["Freenet", "Hyphanet"],
            ExeNames = ["freenet.jar", "wrapper.exe"],
            Resolution = SetupResolution.HyphanetDownloadPage,
            ArtifactKind = SetupArtifactKind.InstallerExe,
            PageUrl = "https://www.hyphanet.org/pages/download.html",
            Notes = "Setup downloads the current signed Windows installer from hyphanet.org. Paste a USK@/CHK@/SK@/KSK@ key " +
                    "in the address bar and it is routed through the local gateway at 127.0.0.1:8888.",
        },
        new AnonNetworkDefinition
        {
            Id = "yggdrasil",
            Name = "Yggdrasil",
            Description = "End-to-end encrypted IPv6 mesh overlay network.",
            Kind = AnonNetworkKind.DirectNetwork,
            DefaultEndpoint = "",
            ProbePorts = [],
            ProcessNames = ["yggdrasil"],
            InstallDirNames = ["Yggdrasil"],
            ExeNames = ["yggdrasil.exe"],
            Resolution = SetupResolution.GitHubLatest,
            ArtifactKind = SetupArtifactKind.InstallerMsi,
            GitHubRepo = "yggdrasil-network/yggdrasil-go",
            GitHubAssetContains = "-x64.msi",
            PageUrl = "https://github.com/yggdrasil-network/yggdrasil-go/releases",
            Notes = "Setup downloads the latest official amd64 .msi from GitHub releases. Once running, Yggdrasil IPv6 " +
                    "addresses in the address bar route directly over the mesh.",
        },
        new AnonNetworkDefinition
        {
            Id = "zeronet",
            Name = "ZeroNet",
            Description = "Decentralized websites (Bitcoin-signed, BitTorrent-served) via a local gateway.",
            Kind = AnonNetworkKind.GatewayHttp,
            DefaultEndpoint = "http://127.0.0.1:43110",
            ProbePorts = [43110],
            ProcessNames = ["ZeroNet"],
            InstallDirNames = ["ZeroNet"],
            ExeNames = ["ZeroNet.exe"],
            Resolution = SetupResolution.Direct,
            ArtifactKind = SetupArtifactKind.Zip,
            DirectUrl = "https://github.com/ZeroNetX/ZeroNet/releases/latest/download/ZeroNet-win.zip",
            PageUrl = "https://zeronet.io/en",
            Notes = "Setup downloads the Windows bundle, unpacks it into the managed folder, and Start runs ZeroNet.exe. " +
                    "Sites are addressed as zeronet://<address> or by their 1… address.",
        },
        new AnonNetworkDefinition
        {
            Id = "lokinet",
            Name = "Lokinet",
            Description = "Low-latency onion-routing overlay (Oxen); .loki / SNApp addresses.",
            Kind = AnonNetworkKind.DirectNetwork,
            DefaultEndpoint = "",
            HostSuffix = ".loki",
            ProbePorts = [],
            ProcessNames = ["lokinet", "lokinet-gui"],
            InstallDirNames = ["Lokinet"],
            ExeNames = ["lokinet.exe", "lokinet-gui.exe", "Lokinet.exe"],
            Resolution = SetupResolution.GitHubLatest,
            ArtifactKind = SetupArtifactKind.InstallerExe,
            GitHubRepo = "oxen-io/lokinet",
            GitHubAssetContains = "-win64.exe",
            PageUrl = "https://lokinet.org/",
            Notes = "Setup downloads the latest official win64 installer from the oxen-io/lokinet GitHub releases. Lokinet routes via " +
                    "its TUN interface + local DNS (127.3.2.1:53) once running; if you front it with a SOCKS5 proxy instead, " +
                    "type that endpoint in the Endpoint box and this profile will use it.",
        },
        new AnonNetworkDefinition
        {
            Id = "gnunet",
            Name = "GNUnet",
            Description = "GNU peer-to-peer framework with anonymous file-sharing (DNS/name system).",
            Kind = AnonNetworkKind.DirectNetwork,
            DefaultEndpoint = "",
            ProbePorts = [],
            ProcessNames = ["gnunet-service"],
            InstallDirNames = ["GNUnet"],
            ExeNames = ["gnunet-service.exe"],
            Resolution = SetupResolution.PageOnly,
            ArtifactKind = SetupArtifactKind.None,
            PageUrl = "https://gnunet.org/en/download.html",
            Notes = "GNUnet has no official Windows binary (GNU/Linux/BSD only), so Setup opens the official download page. " +
                    "If a GNUnet peer is running (e.g. in WSL or a VM), detection reports it and the profile is selectable.",
        },
        new AnonNetworkDefinition
        {
            Id = "ipfs",
            Name = "IPFS",
            Description = "Content-addressed peer-to-peer web; ipfs:// and ipns:// gateways.",
            Kind = AnonNetworkKind.GatewayHttp,
            DefaultEndpoint = "http://127.0.0.1:8080",
            ProbePorts = [8080],
            ProcessNames = ["ipfs"],
            InstallDirNames = ["IPFS", "Kubo"],
            ExeNames = ["ipfs.exe"],
            Resolution = SetupResolution.GitHubLatest,
            ArtifactKind = SetupArtifactKind.Zip,
            GitHubRepo = "ipfs/kubo",
            GitHubAssetContains = "windows-amd64.zip",
            PageUrl = "https://docs.ipfs.tech/install/kubo/",
            Notes = "Setup downloads the latest Kubo windows-amd64.zip from GitHub releases and unpacks it; Start initializes a repo " +
                    "(if needed) and runs the daemon. ipfs://CIDs route through the local gateway at 127.0.0.1:8080.",
        },
        new AnonNetworkDefinition
        {
            Id = "gopher",
            Name = "Gopher",
            Description = "The original (1991) menu-driven Internet protocol — spoken natively, no daemon.",
            Kind = AnonNetworkKind.NativeProtocol,
            DefaultEndpoint = "gopher://",
            ProbePorts = [],
            ProcessNames = [],
            InstallDirNames = [],
            ExeNames = [],
            Resolution = SetupResolution.Builtin,
            Notes = "Built in: type a gopher:// address (e.g. gopher://gopher.floodgap.com) and menus/text render in the tab. " +
                    "Binary payloads are offered as downloads.",
        },
        new AnonNetworkDefinition
        {
            Id = "gemini",
            Name = "Gemini",
            Description = "Privacy-light text protocol (gemini://, port 1965) — spoken natively, no daemon.",
            Kind = AnonNetworkKind.NativeProtocol,
            DefaultEndpoint = "gemini://",
            ProbePorts = [],
            ProcessNames = [],
            InstallDirNames = [],
            ExeNames = [],
            Resolution = SetupResolution.Builtin,
            Notes = "Built in: type a gemini:// address (e.g. gemini://geminiprotocol.net) and text/gemini renders in the tab. " +
                    "Gemini uses trust-on-first-use certificates, so OmniNet accepts self-signed certs and shows the host.",
        },
    ];

    public static AnonNetworkDefinition? ById(string id) =>
        All.FirstOrDefault(d => string.Equals(d.Id, id, StringComparison.OrdinalIgnoreCase));
}
