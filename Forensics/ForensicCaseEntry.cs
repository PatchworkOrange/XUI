namespace XUI.Forensics;

/// <summary>
/// One evidence file inside a forensic case, with recorded integrity hashes.
/// </summary>
public sealed class ForensicCaseEntry
{
    public string Path { get; set; } = "";

    public long Size
 { get; set; }

    public string? Md5
 { get; set; }

    public string? Sha1
 { get; set; }

    public string? Sha256
 { get; set; }

    public string? Note
 { get; set; }
}
