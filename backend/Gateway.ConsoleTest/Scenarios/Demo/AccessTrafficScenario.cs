using AIZTG.Core.Models;
using AIZTG.Core.ZeroTrust;
using AIZTG.Data;
using AIZTG.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AIZTG.ConsoleTest.Scenarios.Demo;

/// <summary>
/// Generates varied access traffic through the real PEP so the committee sees
/// authentic rows in Access Logs, Dashboard and Anomaly Events pages.
/// Each batch is deliberately crafted to exercise one decision path.
/// </summary>
public sealed class AccessTrafficScenario
{
    private readonly IServiceScopeFactory _scopes;
    private readonly Random _rng = new(42);

    public AccessTrafficScenario(IServiceScopeFactory scopes) => _scopes = scopes;

    public async Task<int> RunAsync(CancellationToken ct = default)
    {
        var (emps, devByEmp, lowMedIps, criticalIps) = await LoadAsync(ct);
        if (emps.Count == 0) { Console.WriteLine("[DEMO] no employees — run 'seed' first"); return 1; }

        var before = await CountAsync(ct);
        Console.WriteLine($"[DEMO] AccessRequests before: {before}");

        await Batch("1. Normal weekday working hours",  20, i => Ctx(Pick(emps), devByEmp, "10.0.0.5",               Weekday(i, 10)), ct);
        await Batch("2. Late evening (owned device)",    8, i => Ctx(Pick(emps), devByEmp, "10.0.0.6",               Weekday(i, 20)), ct);
        await Batch("3. Weekend daytime work",           6, i => Ctx(Pick(emps), devByEmp, "192.168.1.3",            Weekend(i, 11)), ct);
        await Batch("4. Unknown device (new laptop)",    8, i => Ctx(Pick(emps), null,     "10.0.0.7",               Weekday(i, 10)), ct);
        await Batch("5. Deep off-hours (2–4 AM)",        6, i => Ctx(Pick(emps), devByEmp, "10.0.0.8",               Weekday(i,  3)), ct);
        await Batch("6. External VPN prefix",            5, i => Ctx(Pick(emps), devByEmp, $"198.51.100.{20 + i}",   Weekday(i, 11)), ct);
        await Batch("7. Flagged Low/Medium threat IP",   5, i => Ctx(Pick(emps), devByEmp, PickIp(lowMedIps, i),     Weekday(i, 14)), ct);
        await Batch("8. Critical threat IP → bypass",    4, i => Ctx(Pick(emps), devByEmp, PickIp(criticalIps, i),   Weekday(i, 12)), ct);

        var after = await CountAsync(ct);
        Console.WriteLine($"[DEMO] AccessRequests added: {after - before} (total now {after})");
        return 0;
    }

    private async Task<(List<Employee>, Dictionary<int, Device>, List<string>, List<string>)> LoadAsync(CancellationToken ct)
    {
        await using var scope = _scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var emps    = await db.Employees.AsNoTracking().OrderBy(e => e.Id).Take(30).ToListAsync(ct);
        var devices = await db.Devices.AsNoTracking().Where(d => d.EmployeeId != null).ToListAsync(ct);
        var devByEmp = devices.GroupBy(d => d.EmployeeId!.Value).ToDictionary(g => g.Key, g => g.First());

        var lowMed   = await db.ThreatIps.AsNoTracking()
            .Where(t => t.Severity == Severity.Low || t.Severity == Severity.Medium)
            .Select(t => t.IpAddress).ToListAsync(ct);
        var critical = await db.ThreatIps.AsNoTracking()
            .Where(t => t.Severity == Severity.Critical)
            .Select(t => t.IpAddress).ToListAsync(ct);

        return (emps, devByEmp, lowMed, critical);
    }

    private async Task<int> CountAsync(CancellationToken ct)
    {
        await using var scope = _scopes.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<AppDbContext>().AccessRequests.CountAsync(ct);
    }

    private async Task Batch(string label, int count, Func<int, AccessContext> factory, CancellationToken ct)
    {
        Console.WriteLine($"[DEMO] · Batch {label} × {count}");
        int allow = 0, mfa = 0, deny = 0;
        for (var i = 0; i < count; i++)
        {
            await using var scope = _scopes.CreateAsyncScope();
            var pep = scope.ServiceProvider.GetRequiredService<IPolicyEnforcementPoint>();
            var result = await pep.EvaluateAsync(factory(i), ct);
            switch (result.Kind)
            {
                case AccessDecisionKind.Allow: allow++; break;
                case AccessDecisionKind.Mfa:   mfa++;   break;
                case AccessDecisionKind.Deny:  deny++;  break;
            }
        }
        Console.WriteLine($"         → Allow={allow}  Mfa={mfa}  Deny={deny}");
    }

    private Employee Pick(List<Employee> emps) => emps[_rng.Next(emps.Count)];

    private static string PickIp(List<string> pool, int i) =>
        pool.Count == 0 ? "203.0.113.99" : pool[i % pool.Count];

    private AccessContext Ctx(Employee emp, Dictionary<int, Device>? devByEmp, string ip, DateTime ts)
    {
        var hasOwned = devByEmp is not null && devByEmp.TryGetValue(emp.Id, out var d);
        var fp       = hasOwned ? devByEmp![emp.Id].DeviceFingerprint : $"new-laptop-{_rng.Next(100000, 999999)}";
        var deviceId = hasOwned ? devByEmp![emp.Id].Id.ToString() : null;
        return new AccessContext(emp.Id, emp.Username, ip, fp, deviceId, ts, "DemoSeeder/1.0");
    }

    // Sun–Thu (Iraq work week). Spreads across the last ~14 days.
    private DateTime Weekday(int offset, int baseHour)
    {
        var d = DateTime.UtcNow.AddDays(-(offset + _rng.Next(0, 3)));
        while (d.DayOfWeek is DayOfWeek.Friday or DayOfWeek.Saturday) d = d.AddDays(-1);
        return new DateTime(d.Year, d.Month, d.Day, baseHour, _rng.Next(0, 60), _rng.Next(0, 60), DateTimeKind.Utc);
    }

    private DateTime Weekend(int offset, int baseHour)
    {
        var d = DateTime.UtcNow.AddDays(-(offset + _rng.Next(0, 3)));
        while (d.DayOfWeek is not (DayOfWeek.Friday or DayOfWeek.Saturday)) d = d.AddDays(-1);
        return new DateTime(d.Year, d.Month, d.Day, baseHour, _rng.Next(0, 60), _rng.Next(0, 60), DateTimeKind.Utc);
    }
}
