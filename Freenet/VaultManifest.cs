namespace XUI.Freenet;

/// <summary>
/// Manifest describing a published vault item: ordered chunk IDs and total size.
/// </summary>
public sealed record VaultManifest(
    string Name,
    long TotalSize,
    List<string> ChunkIds,
    string RootHash);
