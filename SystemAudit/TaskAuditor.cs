namespace XUI.SystemAudit;

/// <summary>
/// Scheduled-task checks (detection only): privileged tasks whose binary (or an
/// unquoted-path prefix) is writable by the current user.
/// </summary>
public static class TaskAuditor
{
    public const string Category = "Scheduled Tasks";

    public static async Task<List<TaskInfo>> EnumerateAsync(CancellationToken ct = default)
    {
        var (_, output) = await CommandCapture.RunAsync("schtasks.exe",
            ["/query", "/fo", "LIST", "/v"], timeoutSeconds: 60, ct).ConfigureAwait(false);
        return ParseTaskList(output);
    }

    public static List<TaskInfo> ParseTaskList(string output)
    {
        var result = new List<TaskInfo>();
        string? name = null;
        string? runAs = null;
        string? taskToRun = null;
        string? schedule = null;

        void Flush()
        {
            if (name != null)
            {
                result.Add(new TaskInfo(name, runAs, taskToRun, schedule));
            }

            name = runAs = taskToRun = schedule = null;
        }

        foreach (string rawLine in output.Replace("\r\n", "\n").Split('\n'))
        {
            string line = rawLine.Trim();
            if (line.Length == 0)
            {
                Flush();
                continue;
            }

            int colon = line.IndexOf(':');
            if (colon < 0)
            {
                continue;
            }

            string key = line[..colon].Trim();
            string value = line[(colon + 1)..].Trim();
            switch (key)
            {
                case "TaskName":
                    Flush();
                    name = value;
                    break;
                case "Run As User":
                    runAs = value;
                    break;
                case "Task To Run":
                    taskToRun = value;
                    break;
                case "Schedule Type":
                    schedule = value;
                    break;
            }
        }

        Flush();
        return result;
    }

    public static List<AuditFinding> Audit(IReadOnlyList<TaskInfo> tasks, Action<string>? log = null)
    {
        var findings = new List<AuditFinding>();
        int privileged = 0;

        foreach (var task in tasks)
        {
            bool privilegedRun = task.RunAsUser != null
                && (task.RunAsUser.Contains("SYSTEM", StringComparison.OrdinalIgnoreCase)
                    || task.RunAsUser.Contains("Administrator", StringComparison.OrdinalIgnoreCase));
            if (!privilegedRun || string.IsNullOrWhiteSpace(task.TaskToRun))
            {
                continue;
            }

            privileged++;

            string exe = Environment.ExpandEnvironmentVariables(WritableProbe.ExtractExePath(task.TaskToRun));
            if (exe.Length == 0)
            {
                continue;
            }

            if (File.Exists(exe) && WritableProbe.CanWriteFile(exe))
            {
                findings.Add(new AuditFinding(Category, "High",
                    $"Writable privileged task binary: {task.Name}",
                    $"Task runs as {task.RunAsUser} but its binary is writable by the current user.",
                    task.TaskToRun,
                    "Restrict write access on binaries run by privileged scheduled tasks."));
            }
            else if (WritableProbe.IsUnquotedWithSpaces(task.TaskToRun))
            {
                findings.Add(new AuditFinding(Category, "Medium",
                    $"Unquoted privileged task path: {task.Name}",
                    $"Task runs as {task.RunAsUser} with an unquoted path containing spaces.",
                    task.TaskToRun,
                    "Quote the task's executable path."));
            }
        }

        findings.Add(new AuditFinding(Category, "Info",
            $"Scheduled tasks enumerated: {tasks.Count}",
            $"{privileged} task(s) run as SYSTEM/Administrator and were checked for writable binaries.",
            "schtasks /query /v",
            "Review Medium/High findings above."));
        log?.Invoke($"Tasks: checked {privileged} privileged tasks");
        return findings;
    }
}
