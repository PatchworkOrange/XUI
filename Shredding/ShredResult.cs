using System.Security.Cryptography;

namespace XUI.Shredding;

/// <summary>
/// Outcome of shredding one file.
/// </summary>
public sealed record ShredResult(long BytesWritten, int Passes, bool Verified);
