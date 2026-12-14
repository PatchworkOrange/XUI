namespace XUI.SystemAudit;

/// <summary>
/// Orchestrates all local privilege-escalation auditors (enumeration and
/// reporting only — no exploitation). Each checker runs independently; a
/// failure in one never aborts the audit.
/// </summary>
public static class AuditEngine
{
    public static IReadOnlyList<string> Categories
 { get; } =
    [
        ServiceAuditor.Category,
        AutorunRegistryAuditor.Category,
        TaskAuditor.Category,
        DriverAuditor.Category,
        PolicyAuditor.Category,
        PathAuditor.Category,
        UserGroupAuditor.Category,
    ];

    public static async Task<AuditReport> RunAsync(
        Action<string>? log = null,
        CancellationToken ct = default)
    {
        var started = DateTimeOffset.UtcNow;
        var report = new AuditReport
        {
            Snapshot = SystemInfoCollector.Collect(),
            StartedAt = started,
        };
        log?.Invoke($"Audit started on {report.Snapshot.HostName} as {report.Snapshot.UserName} ({report.Snapshot.IntegrityLevel} integrity)");

        async Task RunChecker(string name, Func<Task<List<AuditFinding>>> check)
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                var findings = await check().ConfigureAwait(false);
                report.Findings.AddRange(findings);
                log?.Invoke($"{name}: {findings.Count} finding(s)");
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex) when (ex is IOException or InvalidOperationException
                                       or System.ComponentModel.Win32Exception or UnauthorizedAccessException)
            {
                log?.Invoke($"{name}: check failed ({ex.Message})");
            }
        }

        await RunChecker("Services", async () =>
        {
            var services = await ServiceAuditor.EnumerateAsync(ct).ConfigureAwait(false);
            return ServiceAuditor.Audit(services, log);
        });
        await RunChecker("Autoruns", () =>
        {
            return Task.FromResult(AutorunRegistryAuditor.Audit(log));
        });
        await RunChecker("Scheduled tasks", async () =>
        {
            var tasks = await TaskAuditor.EnumerateAsync(ct).ConfigureAwait(false);
            return TaskAuditor.Audit(tasks, log);
        });
        await RunChecker("Drivers", async () =>
        {
            var drivers = await DriverAuditor.EnumerateAsync(ct).ConfigureAwait(false);
            return DriverAuditor.Audit(drivers, log);
        });
        await RunChecker("Policies", () => PolicyAuditor.AuditAsync(ct));
        await RunChecker("PATH", () =>
        {
            return Task.FromResult(PathAuditor.Audit(log));
        });
        await RunChecker("Users & groups", () => UserGroupAuditor.AuditAsync(ct));

        report.Duration = DateTimeOffset.UtcNow - started;
        log?.Invoke($"Audit finished: {report.Findings.Count} findings in {report.Duration.TotalSeconds:0.0}s");
        return report;
    }
}
