using System.Diagnostics;

namespace XUI.Development;

/// <summary>
/// Executes a <see cref="BuildPlan"/> step by step, streaming each output line to
/// the log callback (invoked on thread-pool threads). Stops at the first failure;
/// cancellation kills the running tool.
/// </summary>
public static class BuildRunner
{
    public static async Task<BuildResult> RunAsync(
        BuildPlan plan,
        Action<string> log,
        CancellationToken ct = default)
    {
        foreach (var step in plan.Steps)
        {
            ct.ThrowIfCancellationRequested();
            if (step.ExePath == null)
            {
                if (step.Optional)
                {
                    log($"Skipping optional step '{step.Name}' (tool not found: {string.Join(", ", step.ExeCandidates)})");
                    continue;
                }

                log($"Missing tool for step '{step.Name}': {string.Join(", ", step.ExeCandidates)}");
                return new BuildResult(false, -1, step.Name);
            }

            log($"> {Path.GetFileName(step.ExePath)} {step.Arguments}");
            int exitCode = await RunToolAsync(step, log, ct).ConfigureAwait(false);
            if (exitCode != 0)
            {
                log($"*** Step '{step.Name}' failed (exit code {exitCode})");
                return new BuildResult(false, exitCode, step.Name);
            }
        }

        log("Build succeeded.");
        return new BuildResult(true, 0, null);
    }

    private static async Task<int> RunToolAsync(BuildPlanStep step, Action<string> log, CancellationToken ct)
    {
        var psi = new ProcessStartInfo(step.ExePath!)
        {
            Arguments = step.Arguments,
            WorkingDirectory = step.WorkingDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        using var process = Process.Start(psi)!;
        using var registration = ct.Register(() =>
        {
            try
            {
                if (!process.HasExited)
                {
                    process.Kill();
                }
            }
            catch (Exception)
            {
            }
        });
        var t1 = PumpAsync(process.StandardOutput, log);
        var t2 = PumpAsync(process.StandardError, log);
        await process.WaitForExitAsync(ct).ConfigureAwait(false);
        await Task.WhenAll(t1, t2).ConfigureAwait(false);
        return process.ExitCode;
    }

    private static async Task PumpAsync(StreamReader reader, Action<string> log)
    {
        string? line;
        while ((line = await reader.ReadLineAsync()) != null)
        {
            log(line);
        }
    }
}
