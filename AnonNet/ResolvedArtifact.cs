namespace XUI.AnonNet;

/// <summary>
/// A concrete download located from a network definition's release source.
/// </summary>
public sealed record ResolvedArtifact(
    string FileName,
    string Url,
    SetupArtifactKind Kind,
    string? ExpectedSha256);
