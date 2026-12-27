using AIZTG.Data;
using AIZTG.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AIZTG.ConsoleTest.Scenarios.Demo;

/// <summary>
/// Seeds the AnomalyEvents table with IDS-style events that don't arise from logins
/// (port scans, brute-force bursts, ML anomalies flagged out-of-band, manual flags).
/// Feeds the Anomaly Events + Intrusion Detection dashboard pages.
/// Guarded: no-op if table already holds >= 15 rows.
/// </summary>
public sealed class AnomalyEventSeedScenario
{
    private const int MinRows = 15;
    private readonly IServiceScopeFactory _scopes;
    private readonly Random _rng = new(43);

    public AnomalyEventSeedScenario(IServiceScopeFactory scopes) => _scopes = scopes;

    public async Task<int> RunAsync(CancellationToken ct = default)
    {
        await using var scope = _scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        if (await db.AnomalyEvents.CountAsync(ct) >= MinRows)
        {
            Console.WriteLine($"[DEMO] AnomalyEvents already >= {MinRows} — skip");
            return 0;
        }

        var emps = await db.Employees.AsNoTracking().OrderBy(e => e.Id).Take(20).Select(e => e.Id).ToListAsync(ct);
        if (emps.Count == 0) { Console.WriteLine("[DEMO] no employees — run 'seed' first"); return 1; }

        var events = new List<AnomalyEvent>();
        var now    = DateTime.UtcNow;

        events.AddRange(Build(5, i => new AnomalyEvent
        {
            EmployeeId    = emps[i % emps.Count],
            Kind          = AnomalyKind.BruteForce,
            Severity      = i < 2 ? Severity.High : Severity.Medium,
            Evidence      = $"{6 + i} failed logins within 10 minutes from 198.51.100.{77 + i}",
            SourceIp      = $"198.51.100.{77 + i}",
            DetectedAtUtc = now.AddHours(-(2 + i * 5))
        }));

        events.AddRange(Build(4, i => new AnomalyEvent
        {
            EmployeeId    = null,
            Kind          = AnomalyKind.PortScan,
            Severity      = i == 0 ? Severity.High : Severity.Medium,
            Evidence      = $"Scan of 14 common ports on 10.0.0.{20 + i} within 6 s",
            SourceIp      = $"198.51.100.{120 + i}",
            DetectedAtUtc = now.AddDays(-1).AddHours(-i)
        }));

        events.AddRange(Build(3, i => new AnomalyEvent
        {
            EmployeeId    = emps[(i + 5) % emps.Count],
            Kind          = AnomalyKind.MLAnomaly,
            Severity      = Severity.Medium,
            Evidence      = $"RandomizedPCA score {0.82 + i * 0.05:F2} — out-of-distribution login features",
            SourceIp      = $"10.0.0.{30 + i}",
            DetectedAtUtc = now.AddDays(-2).AddHours(-(i * 3))
        }));

        events.AddRange(Build(3, i => new AnomalyEvent
        {
            EmployeeId    = emps[(i + 8) % emps.Count],
            Kind          = AnomalyKind.NewDevice,
            Severity      = Severity.Low,
            Evidence      = $"First-seen fingerprint 'laptop-{_rng.Next(100000, 999999)}' for employee #{emps[(i + 8) % emps.Count]}",
            SourceIp      = $"10.0.0.{40 + i}",
            DetectedAtUtc = now.AddDays(-3).AddHours(-i)
        }));

        events.AddRange(Build(2, i => new AnomalyEvent
        {
            EmployeeId    = null,
            Kind          = AnomalyKind.UnusualTraffic,
            Severity      = Severity.Low,
            Evidence      = $"Burst of {40 + i * 10} outbound requests to non-whitelisted host",
            SourceIp      = $"10.0.0.{50 + i}",
            DetectedAtUtc = now.AddDays(-4).AddHours(-i)
        }));

        db.AnomalyEvents.AddRange(events);
        await db.SaveChangesAsync(ct);
        Console.WriteLine($"[DEMO] AnomalyEvents seeded: {events.Count}");
        return 0;
    }

    private static IEnumerable<AnomalyEvent> Build(int count, Func<int, AnomalyEvent> factory)
    {
        for (var i = 0; i < count; i++) yield return factory(i);
    }
}
