namespace XUI.PE;

/// <summary>
/// Full section header facts plus decoded characteristic flags and Shannon entropy.
/// </summary>
public sealed record PeSectionDetail(
    string Name,
    uint VirtualSize,
    uint VirtualAddress,
    uint RawSize,
    uint RawOffset,
    uint CharacteristicsRaw)
{
    public List<string> Flags { get; init; } = [];

    public double Entropy
 { get; init; }

    public bool IsExecutable => (CharacteristicsRaw & 0x20000000) != 0;
    public bool IsWritable => (CharacteristicsRaw & 0x80000000) != 0;
    public bool IsReadable => (CharacteristicsRaw & 0x40000000) != 0;
    public string DisplayEntropy => Entropy.ToString("0.00");
}
