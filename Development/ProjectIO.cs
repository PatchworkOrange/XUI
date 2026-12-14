using System.Text.Json;

namespace XUI.Development;

/// <summary>
/// Loads/saves .rad64proj JSON project files (plain data, no embedded commands).
/// </summary>
public static class ProjectIO
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    public static RadProject Load(string path, out string projectDir)
    {
        projectDir = Path.GetDirectoryName(Path.GetFullPath(path)) ?? ".";
        var project = JsonSerializer.Deserialize<RadProject>(File.ReadAllText(path)) ?? new RadProject();
        if (LanguageProfileCatalog.ById(project.ProfileId) == null)
        {
            project.ProfileId = "masm-x64";
        }

        project.Sources ??= [];
        project.OpenFiles ??= [];
        return project;
    }

    public static void Save(RadProject project, string path)
    {
        string? dir = Path.GetDirectoryName(Path.GetFullPath(path));
        if (dir != null)
        {
            Directory.CreateDirectory(dir);
        }

        File.WriteAllText(path, JsonSerializer.Serialize(project, Options));
    }
}
