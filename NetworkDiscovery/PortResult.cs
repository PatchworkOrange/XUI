namespace XUI.NetworkDiscovery;

/// <summary>
/// Outcome of one TCP connect probe.
/// </summary>
public sealed record PortResult(int Port, string Service, bool IsOpen);
