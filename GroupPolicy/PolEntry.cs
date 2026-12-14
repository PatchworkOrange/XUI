using System.Text;

namespace XUI.GroupPolicy;

/// <summary>
/// One setting parsed from a registry.pol (PReg) file.
/// </summary>
public sealed record PolEntry(string Hive, string Key, string ValueName, uint Type, byte[] Data)
{
    public string TypeName => Type switch
    {
        1 => "REG_SZ",
        2 => "REG_EXPAND_SZ",
        3 => "REG_BINARY",
        4 => "REG_DWORD",
        7 => "REG_MULTI_SZ",
        11 => "REG_QWORD",
        _ => $"REG_{Type}",
    };

    /// <summary>
    /// Human-readable rendering of <see cref="Data"/> according to the registry type.
    /// </summary>
    public string DataText => Type switch
    {
        1 or 2 => Encoding.Unicode.GetString(Data).TrimEnd('\0'),
        7 => string.Join("; ", Encoding.Unicode.GetString(Data).Split('\0', StringSplitOptions.RemoveEmptyEntries)),
        4 when Data.Length >= 4 => FormatDword(BitConverter.ToUInt32(Data)),
        11 when Data.Length >= 8 => BitConverter.ToUInt64(Data).ToString(),
        _ => FormatBinary(Data),
    };

    private static string FormatDword(uint value) => $"{value} (0x{value:X8})";

    private static string FormatBinary(byte[] data)
    {
        if (data.Length == 0)
        {
            return "";
        }

        int shown = Math.Min(data.Length, 64);
        string hex = Convert.ToHexString(data.AsSpan(0, shown));
        string spaced = string.Join(" ", Enumerable.Range(0, shown).Select(i => hex.Substring(i * 2, 2)));
        return data.Length > shown ? spaced + " …" : spaced;
    }
}
