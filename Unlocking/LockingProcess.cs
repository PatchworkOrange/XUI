namespace XUI.Unlocking;

/// <summary>
/// One application the Restart Manager reports as using a resource.
/// </summary>
public sealed record LockingProcess(int Pid, string Name, int AppType, bool Restartable)
{
    /// <summary>
    /// Friendly application type name (RM_APP_TYPE).
    /// </summary>
    public string AppTypeName => AppType switch
    {
        0 => "Unknown",
        1 => "Main window",
        2 => "Other",
        3 => "Service",
        4 => "Explorer",
        5 => "Console",
        6 => "Critical",
        _ => AppType.ToString(),
    };
}
