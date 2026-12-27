using AIZTG.Core.Network;
using AIZTG.Data;
using AIZTG.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace AIZTG.ConsoleTest.Scenarios;

public sealed class Phase3BruteForceScenario
{
    private const string AttackerIp = "198.51.100.99";
    private const int    Injected   = 6;

    private readonly AppDbContext       _db;
    private readonly IIntrusionDetector _ids;

    public Phase3BruteForceScenario(AppDbContext db, IIntrusionDetector ids)
    {
        _db = db; _ids = ids;
    }

    public async Task<int> RunAsync(CancellationToken ct = default)
    {
        var emp = await _db.Employees.AsNoTracking().OrderBy(e => e.Id).FirstAsync(ct);
        var now = DateTime.UtcNow;

        ScenarioTrace.Net($"Injecting {Injected} failed logins from {AttackerIp} within 60s ...");
        for (var i = 0; i < Injected; i++)
        {
            _db.LoginLogs.Add(new LoginLog
            {
                EmployeeId        = emp.Id,
                HourOfDay         = now.Hour,
                DayOfWeek         = (int)now.DayOfWeek,
                ClientIp          = AttackerIp,
                DeviceFingerprint = "attacker-fp",
                LoginDurationSec  = 0,
                PrevFailCount24h  = i,
                Success           = false,
                IsLabeledAnomaly  = false,
                TimestampUtc      = now.AddSeconds(-i * 5)
            });
        }
        await _db.SaveChangesAsync(ct);

        var before = await _db.AnomalyEvents.CountAsync(a => a.Kind == AnomalyKind.BruteForce, ct);

        ScenarioTrace.Net("Running IDS.AnalyzeAsync ...");
        var alerts = await _ids.AnalyzeAsync(now, ct);
        foreach (var a in alerts)
            ScenarioTrace.Ids($"{a.Kind}  sev={a.Severity}  ip={a.SourceIp ?? "-"}  — {a.Evidence}");

        var after = await _db.AnomalyEvents.CountAsync(a => a.Kind == AnomalyKind.BruteForce, ct);
        var delta = after - before;

        ScenarioTrace.Assert(delta >= 1, $"BruteForce AnomalyEvents added (got {delta}, expected ≥1)");
        ScenarioTrace.Assert(alerts.Any(a => a.Kind == AnomalyKind.BruteForce && a.SourceIp == AttackerIp),
            "alert names attacker IP");

        return delta >= 1 ? 0 : 1;
    }
}
