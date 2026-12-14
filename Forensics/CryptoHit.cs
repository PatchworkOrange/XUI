namespace XUI.Forensics;

/// <summary>
/// One cryptographic-constant hit inside a binary.
/// </summary>
public sealed record CryptoHit(string Name, long Offset, string ContextHex);
