namespace XUI.Forensics;

/// <summary>
/// Clustering outcome: fingerprints, pairwise similarity matrix, and groups.
/// </summary>
public sealed class GenealogyResult
{
    public required IReadOnlyList<PeFingerprint> Fingerprints
 { get; init; }

    public required float[,] Similarity
 { get; init; }

    public required IReadOnlyList<IReadOnlyList<int>> Groups
 { get; init; }
}
