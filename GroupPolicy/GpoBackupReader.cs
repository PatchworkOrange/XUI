using System.Xml.Linq;

namespace XUI.GroupPolicy;

/// <summary>
/// Reads a GPO backup folder (the standard structure produced by GPMC/Backup-GPO):
/// locates GPT.INI (versions), gpreport.xml (name/id), and every registry.pol
/// (Machine/User hives by parent folder name).
/// </summary>
public static class GpoBackupReader
{
    public static GpoBackupInfo Read(string folder)
    {
        string full = Path.GetFullPath(folder);
        var info = new GpoBackupInfo { SourcePath = full };

        // --- settings from every registry.pol under the folder ---
        foreach (string pol in Directory.EnumerateFiles(full, "registry.pol", SearchOption.AllDirectories)
                     .OrderBy(p => p, StringComparer.OrdinalIgnoreCase))
        {
            string? parent = Path.GetDirectoryName(pol);
            string hive = string.Equals(Path.GetFileName(parent), "Machine", StringComparison.OrdinalIgnoreCase)
                ? "Machine"
                : string.Equals(Path.GetFileName(parent), "User", StringComparison.OrdinalIgnoreCase)
                    ? "User"
                    : Path.GetFileName(parent) ?? "Unknown";
            try
            {
                info.Settings.AddRange(RegistryPolParser.Parse(File.ReadAllBytes(pol), hive));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
            {
                // Skip unreadable/corrupt pol files; the rest still load.
            }
        }

        // --- GPT.INI versions ---
        string? gptIni = Directory.EnumerateFiles(full, "GPT.INI", SearchOption.AllDirectories)
            .OrderBy(p => p.Length).FirstOrDefault();
        if (gptIni != null)
        {
            try
            {
                string? section = null;
                foreach (string raw in File.ReadAllLines(gptIni))
                {
                    string line = raw.Trim();
                    if (line.StartsWith('['))
                    {
                        section = line;
                        continue;
                    }

                    if (section == "[General]" && line.StartsWith("Version=", StringComparison.OrdinalIgnoreCase) &&
                        int.TryParse(line["Version=".Length..], out int version))
                    {
                        info.GptVersion = version;
                        info.MachineVersion = version & 0xFFFF;
                        info.UserVersion = (version >> 16) & 0xFFFF;
                    }
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
            }
        }

        // --- name/id from gpreport.xml (fallback: {GUID} folder name) ---
        string? report = Directory.EnumerateFiles(full, "gpreport.xml", SearchOption.AllDirectories)
            .OrderBy(p => p.Length).FirstOrDefault();
        if (report != null)
        {
            try
            {
                var doc = XDocument.Load(report);
                info.Name = FirstElementValue(doc, "Name");
                info.Id = FirstElementValue(doc, "Identifier");
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Xml.XmlException)
            {
            }
        }

        info.Name ??= Path.GetFileName(full.TrimEnd('\\'));
        if (info.Id == null)
        {
            string folderName = Path.GetFileName(full.TrimEnd('\\'));
            if (folderName.StartsWith('{'))
            {
                info.Id = folderName;
            }
        }

        return info;
    }

    private static string? FirstElementValue(XDocument doc, string localName) =>
        doc.Descendants().FirstOrDefault(e => e.Name.LocalName == localName)?.Value;
}
