namespace XUI.Resources;

/// <summary>
/// Outcome of <see cref="PeResourceWriter.ReplaceResources"/>.
/// </summary>
public sealed record PeResourceWriteResult(byte[] PeBytes, IReadOnlyList<string> Warnings);
