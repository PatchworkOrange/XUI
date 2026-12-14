namespace XUI.PE;

/// <summary>
/// Shannon entropy measured at a file offset (sliding-window graphs).
/// </summary>
public sealed record EntropyPoint(long Offset, double Entropy);
