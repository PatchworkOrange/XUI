namespace XUI.PE;

/// <summary>
/// Outcome of an image-base change (see <see cref="PeRebuilder.ChangeImageBase"/>).
/// </summary>
public sealed record PeRebaseResult(int RelocationsAdjusted, List<string> Warnings);
