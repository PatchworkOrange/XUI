using System.Text.Json;

namespace XUI.Forensics;

/// <summary>
/// A forensic case file (.ftk64.json): evidence entries with integrity hashes.
/// </summary>
public sealed class ForensicCase
{
    public string Format { get; set; } = "ForensicLite64/1";
    public DateTimeOffset Created { get; set; } = DateTimeOffset.Now;
    public List<ForensicCaseEntry> Evidence { get; set; } = [];

    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    public void Save(string path) =>
        File.WriteAllText(path, JsonSerializer.Serialize(this, Options));

    public static ForensicCase? Load(string path)
    {
        try
        {
            if (!File.Exists(path))
            {
                return null;
            }

            return JsonSerializer.Deserialize<ForensicCase>(File.ReadAllText(path), Options);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }
}
