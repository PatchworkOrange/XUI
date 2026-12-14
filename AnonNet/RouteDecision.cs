namespace XUI.AnonNet;

/// <summary>
/// Where an address-bar entry should go: which network profile serves the tab,
/// the URL the engine should navigate to, and whether it is a native-protocol
/// (gopher/gemini) fetch instead of a web navigation.
/// </summary>
public sealed record RouteDecision(
    string NetworkId,
    string Url,
    bool IsNative,
    string? NativeScheme);
