namespace XUI.AnonNet;

/// <summary>
/// Detection outcome for one network on this machine.
/// </summary>
public sealed record NetworkProbeResult(
    AnonNetworkDefinition Definition,
    bool Installed,
    bool Running,
    bool EndpointListening,
    string? InstallPath,
    string Detail);
