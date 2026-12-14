namespace XUI.GroupPolicy;

/// <summary>
/// Metadata read from a GPO backup folder (GPT.INI + gpreport/manifest + registry.pol settings).
/// </summary>
public sealed class GpoBackupInfo
{
    public required string SourcePath
 { get; init; }

    /// <summary>
    /// GPO display name (from gpreport.xml when present, else the folder name).
    /// </summary>
    public string? Name
 { get; set; }

    /// <summary>
    /// GPO/back-up identifier (from gpreport.xml, else a {GUID} folder name).
    /// </summary>
    public string? Id
 { get; set; }

    /// <summary>
    /// Combined GPT.INI version number.
    /// </summary>
    public int? GptVersion
 { get; set; }

    /// <summary>
    /// Machine version (low word of GPT.INI Version), or -1 when unknown.
    /// </summary>
    public int MachineVersion { get; set; } = -1;

    /// <summary>
    /// User version (high word of GPT.INI Version), or -1 when unknown.
    /// </summary>
    public int UserVersion { get; set; } = -1;

    public List<PolEntry> Settings { get; } = [];
}
