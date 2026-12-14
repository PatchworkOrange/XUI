namespace XUI.Recovery;

/// <summary>
/// Thrown when a volume cannot be opened (typically: administrator rights required).
/// </summary>
public sealed class VolumeAccessException(string message) : Exception(message)
{
}
