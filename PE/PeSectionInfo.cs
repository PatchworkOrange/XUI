namespace XUI.PE;

/// <summary>
/// One PE section (virtual addresses absolute, image base included).
/// </summary>
public sealed record PeSectionInfo(string Name, ulong VirtualAddress, int VirtualSize, int RawSize, int RawOffset, bool Executable);
