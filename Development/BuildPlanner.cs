namespace XUI.Development;

/// <summary>
/// Turns a <see cref="LanguageProfile"/> + <see cref="RadProject"/> into a concrete
/// <see cref="BuildPlan"/>: expands placeholders, infers the entry point from the
/// primary source, resolves executable paths and SDK lib/include directories.
/// </summary>
public static class BuildPlanner
{
    public static BuildPlan CreatePlan(
        LanguageProfile profile,
        RadProject project,
        string projectDir,
        string primarySource,
        IReadOnlyList<string> allSources)
    {
        string baseName = Path.GetFileNameWithoutExtension(primarySource);
        string subsystem = project.Subsystem switch
        {
            "Windows" => "WINDOWS",
            "DLL" => "WINDOWS",
            _ => "CONSOLE",
        };
        string outputName = !string.IsNullOrWhiteSpace(project.OutputName)
            ? project.OutputName
            : project.Name + (project.Subsystem == "DLL" ? ".dll" : ".exe");
        string outputPath = Path.IsPathRooted(outputName) ? outputName : Path.Combine(projectDir, outputName);

        string entry = InferEntry(project, profile, primarySource);
        var libDirs = ToolchainLocator.WindowsSdkLibDirs(profile.Is64Bit);
        var incDirs = ToolchainLocator.WindowsSdkIncludeDirs();

        string defFile = "";
        string resFiles = "";
        try
        {
            string? def = Directory.GetFiles(projectDir, "*.def").FirstOrDefault();
            if (def != null)
            {
                defFile = $"\"{def}\"";
            }

            resFiles = string.Join(" ", Directory.GetFiles(projectDir, "*.res")
                .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
                .Select(f => $"\"{f}\""));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }

        var placeholders = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["{DIR}"] = projectDir,
            ["{SRC}"] = primarySource,
            ["{SRCS}"] = string.Join(" ", allSources.Select(s => $"\"{s}\"")),
            ["{OBJ}"] = Path.Combine(projectDir, baseName + ".obj"),
            ["{OUT}"] = outputPath,
            ["{BASE}"] = baseName,
            ["{NAME}"] = project.Name,
            ["{SUBSYSTEM}"] = subsystem,
            ["{ENTRY}"] = entry,
            ["{LIBDIRS}"] = string.Join(" ", libDirs.Select(d => $"/LIBPATH:\"{d}\"")),
            ["{INCDIRS}"] = string.Join(" ", incDirs.Select(d => $"/I\"{d}\"")),
            ["{LIBS}"] = subsystem == "WINDOWS" ? "kernel32.lib user32.lib" : "kernel32.lib",
            ["{DLLFLAG}"] = project.Subsystem == "DLL" ? "/DLL" : "",
            ["{DEFFILE}"] = defFile,
            ["{RESFILES}"] = resFiles,
        };

        string Expand(string template)
        {
            string result = template;
            foreach (var (key, value) in placeholders)
            {
                result = result.Replace(key, value, StringComparison.Ordinal);
            }

            return result;
        }

        var steps = new List<BuildPlanStep>();
        for (int i = 0; i < profile.Steps.Count; i++)
        {
            var definition = profile.Steps[i];
            string args = Expand(definition.ArgumentsTemplate);
            if (i == 0 && !string.IsNullOrWhiteSpace(project.ExtraArgs))
            {
                args += " " + project.ExtraArgs;
            }

            string? exe = ToolchainLocator.FindExe(definition.ExeCandidates, [projectDir]);
            steps.Add(new BuildPlanStep(
                definition.Name, exe, definition.ExeCandidates, args.Trim(), projectDir, definition.Optional));
        }

        return new BuildPlan(steps, outputPath, projectDir);
    }

    private static string InferEntry(RadProject project, LanguageProfile profile, string primarySource)
    {
        if (project.Subsystem == "DLL")
        {
            return "DllMain";
        }

        string text = "";
        try
        {
            text = File.ReadAllText(primarySource);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }

        if (text.Contains("DllMain", StringComparison.Ordinal))
        {
            return "DllMain";
        }

        if (text.Contains("WinMain", StringComparison.Ordinal))
        {
            return "WinMain";
        }

        return profile.EntryPoint;
    }
}
