namespace XUI.Processes;

/// <summary>
/// One open system handle (from NtQuerySystemInformation).
/// </summary>
public sealed record SystemHandleInfo(
    int ProcessId,
    ushort HandleValue,
    byte ObjectTypeNumber,
    string TypeName,
    uint GrantedAccess,
    ulong ObjectAddress)
{
    /// <summary>
    /// Handle value formatted like "0x1234".
    /// </summary>
    public string HandleText => $"0x{HandleValue:X}";
}
