namespace XUI.AnonNet;

/// <summary>
/// What happens to a downloaded artifact during setup.
/// </summary>
public enum SetupArtifactKind
{
    /// <summary>
    /// ZIP archive — extract into the managed network folder.
    /// </summary>
    Zip,
    /// <summary>
    /// Windows .exe installer — launch it (user completes the wizard/UAC).
    /// </summary>
    InstallerExe,
    /// <summary>
    /// Windows .msi installer — launch it (user completes the wizard/UAC).
    /// </summary>
    InstallerMsi,
    /// <summary>
    /// Standalone .jar — keep in the managed folder, run with Java.
    /// </summary>
    Jar,
    /// <summary>
    /// No artifact — network is built in or page-only.
    /// </summary>
    None,
}
