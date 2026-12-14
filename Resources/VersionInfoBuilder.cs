using System.Text;

namespace XUI.Resources;

/// <summary>
/// Builds a VS_VERSIONINFO resource (fixed file info + StringFileInfo +
/// VarFileInfo) with proper DWORD alignment throughout.
/// </summary>
public static class VersionInfoBuilder
{
    public static byte[] Build(
        string productName,
        string fileDescription,
        string companyName,
        string version = "1.0.0.0",
        string originalFilename = "",
        ushort languageId = 1033)
    {
        var (fileMs, fileLs) = SplitVersion(version);

        using var fixedInfo = new MemoryStream();
        using (var w = new BinaryWriter(fixedInfo, new UTF8Encoding(false), leaveOpen: true))
        {
            w.Write(0xFEEF04BDu);          // signature
            w.Write(0x00010000u);          // structure version
            w.Write(fileMs);
            w.Write(fileLs);
            w.Write(fileMs);               // product version MS
            w.Write(fileLs);               // product version LS
            w.Write(0x3Fu);                // file flags mask
            w.Write(0u);                   // file flags
            w.Write(0x00040004u);          // file OS: NT + 32-bit
            w.Write(1u);                   // file type: executable
            w.Write(0u);                   // file subtype
            w.Write(0u);                   // file date MS
            w.Write(0u);                   // file date LS
        }

        string langHex = $"{languageId:X4}04B0";
        var stringTable = Node(langHex, 1, null,
        [
            StringNode("FileVersion", version),
            StringNode("ProductVersion", version),
            StringNode("ProductName", productName),
            StringNode("FileDescription", fileDescription),
            StringNode("CompanyName", companyName),
            StringNode("OriginalFilename", originalFilename),
            StringNode("InternalName", productName),
        ]);
        var stringFileInfo = Node("StringFileInfo", 1, null, [stringTable]);

        using var translation = new MemoryStream();
        using (var w = new BinaryWriter(translation, new UTF8Encoding(false), leaveOpen: true))
        {
            w.Write(languageId);
            w.Write((ushort)0x04B0);
        }

        var varFileInfo = Node("VarFileInfo", 1, null,
        [
            Node("Translation", 0, translation.ToArray(), []),
        ]);

        return Node("VS_VERSION_INFO", 0, fixedInfo.ToArray(), [stringFileInfo, varFileInfo]);
    }

    private static byte[] StringNode(string key, string value) =>
        Node(key, 1, Encoding.Unicode.GetBytes(value + '\0'), []);

    private static byte[] Node(string key, ushort type, byte[]? value, IReadOnlyList<byte[]> children)
    {
        using var ms = new MemoryStream();
        using (var w = new BinaryWriter(ms, new UTF8Encoding(false), leaveOpen: true))
        {
            w.Write((ushort)0); // length placeholder
            w.Write((ushort)(value?.Length ?? 0));
            w.Write(type);
            w.Write(Encoding.Unicode.GetBytes(key + '\0'));
            PadTo4(w, ms);
            if (value != null)
            {
                w.Write(value);
            }

            long afterValue = ms.Position;
            PadTo4(w, ms);
            foreach (byte[] child in children)
            {
                w.Write(child);
            }

            long total = ms.Position;
            ms.Position = 0;
            w.Write((ushort)total);
            ms.Position = total;
            _ = afterValue;
        }

        return ms.ToArray();
    }

    private static void PadTo4(BinaryWriter writer, Stream stream)
    {
        long pad = (4 - (stream.Position % 4)) % 4;
        for (long i = 0; i < pad; i++)
        {
            writer.Write((byte)0);
        }
    }

    private static (uint Ms, uint Ls) SplitVersion(string version)
    {
        var parts = version.Split('.')
            .Select(p => int.TryParse(p, out int v) ? (ushort)Math.Clamp(v, 0, ushort.MaxValue) : (ushort)0)
            .ToArray();
        while (parts.Length < 4)
        {
            parts = [.. parts, (ushort)0];
        }

        uint ms = (uint)((parts[0] << 16) | parts[1]);
        uint ls = (uint)((parts[2] << 16) | parts[3]);
        return (ms, ls);
    }
}
