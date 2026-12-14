namespace XUI.Disassembly;

/// <summary>
/// One decoded instruction from a linear sweep.
/// </summary>
public sealed record DisasmInstruction(
    ulong Address,
    int Offset,
    int Length,
    string Mnemonic,
    string Operands,
    ulong? BranchTarget,
    byte[] Bytes)
{
    public string Text => Operands.Length == 0 ? Mnemonic : $"{Mnemonic} {Operands}";

    public string BytesHex => string.Join(" ", Bytes.Select(b => b.ToString("X2")));

    public bool IsCall => Mnemonic == "call";
    public bool IsJump => Mnemonic == "jmp" || (Mnemonic.Length > 1 && Mnemonic[0] == 'j' && Mnemonic != "jmp");
    public bool IsReturn => Mnemonic == "ret";
}
