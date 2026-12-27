using AIZTG.Data;
using AIZTG.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AIZTG.ConsoleTest.Scenarios.Demo;

/// <summary>
/// Seeds NetworkLogs with a realistic mix of Ping / PortScan / Resolve history so
/// Network Monitor and IP Scanner pages show live-looking activity, and the network
/// ML detector has enough rows to train on (~60 normal + 5 unusual).
/// Guarded: no-op if table already holds >= MinRows.
/// </summary>
public sealed class NetworkLogSeedScenario
{
    private const int MinRows = 50;
    private readonly IServiceScopeFactory _scopes;

    public NetworkLogSeedScenario(IServiceScopeFactory scopes) => _scopes = scopes;

    public async Task<int> RunAsync(CancellationToken ct = default)
    {
        await using var scope = _scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        if (await db.NetworkLogs.CountAsync(ct) >= MinRows)
        {
            Console.WriteLine($"[DEMO] NetworkLogs already >= {MinRows} — skip");
            return 0;
        }

        var adminId = await db.Employees.AsNoTracking()
            .Where(e => e.Role == EmployeeRole.Admin || e.Role == EmployeeRole.SecurityOfficer)
            .OrderBy(e => e.Id).Select(e => (int?)e.Id).FirstOrDefaultAsync(ct);

        var now  = DateTime.UtcNow;
        var rng  = new Random(42);
        var logs = new List<NetworkLog>();

        logs.AddRange(BuildNormalPings(now, rng, adminId));
        logs.AddRange(BuildNormalPortScans(now, rng, adminId));
        logs.AddRange(BuildNormalResolves(now, rng, adminId));
        logs.AddRange(BuildUnusualRows(now, adminId, out var unusualCount));

        db.NetworkLogs.AddRange(logs);
        await db.SaveChangesAsync(ct);
        Console.WriteLine($"[DEMO] NetworkLogs seeded: {logs.Count} (Ping+PortScan+Resolve, incl. {unusualCount} unusual for ML)");
        return 0;
    }

    private static List<NetworkLog> BuildNormalPings(DateTime now, Random rng, int? adminId)
    {
        string[] internalIps =
        {
            "10.0.0.5", "10.0.0.10", "10.0.0.20", "10.0.0.25", "10.0.0.50", "10.0.0.60",
            "192.168.1.1", "192.168.1.10", "192.168.1.20", "127.0.0.1"
        };
        var list = new List<NetworkLog>();
        for (var i = 0; i < 25; i++)
        {
            var ip      = internalIps[i % internalIps.Length];
            var success = rng.NextDouble() > 0.12;
            var rtt     = 4 + rng.Next(0, 30);
            list.Add(new NetworkLog
            {
                TargetIp             = ip,
                ScanType             = ScanType.Ping,
                Result               = success ? $"Reachable · rtt={rtt} ms" : "Timeout after 1000 ms",
                ExecutedByEmployeeId = adminId,
                TimestampUtc         = now.AddMinutes(-(i * 17 + 5))
            });
        }
        return list;
    }

    private static List<NetworkLog> BuildNormalPortScans(DateTime now, Random rng, int? adminId)
    {
        (string ip, string result)[] templates =
        {
            ("10.0.0.5",    "Open: 22, 80, 443 · Closed: 21, 3306, 5432"),
            ("10.0.0.10",   "Open: 80, 443 · Closed: 22, 21, 3306"),
            ("10.0.0.20",   "Open: 3389 · Closed: 22, 80"),
            ("10.0.0.50",   "Open: 22, 443 · Closed: 21, 25"),
            ("192.168.1.1", "Open: 53, 80, 443 · Filtered: 22"),
            ("192.168.1.10","Open: 22 · Closed: 21, 80, 443"),
            ("127.0.0.1",   "Open: 22 · Closed: 80, 443, 3306")
        };
        var list = new List<NetworkLog>();
        for (var i = 0; i < 18; i++)
        {
            var tpl = templates[rng.Next(templates.Length)];
            list.Add(new NetworkLog
            {
                TargetIp             = tpl.ip,
                ScanType             = ScanType.PortScan,
                Result               = tpl.result,
                ExecutedByEmployeeId = adminId,
                TimestampUtc         = now.AddMinutes(-(i * 31 + 18))
            });
        }
        return list;
    }

    private static List<NetworkLog> BuildNormalResolves(DateTime now, Random rng, int? adminId)
    {
        (string host, string ip)[] templates =
        {
            ("portal.local",         "10.0.0.50"),
            ("sharepoint.gov.local", "10.0.0.60"),
            ("mail.gov.local",       "10.0.0.25"),
            ("hr.gov.local",         "10.0.0.20"),
            ("reports.gov.local",    "10.0.0.30"),
            ("intranet.gov.local",   "10.0.0.40"),
            ("github.com",           "140.82.121.4")
        };
        var list = new List<NetworkLog>();
        for (var i = 0; i < 17; i++)
        {
            var tpl = templates[rng.Next(templates.Length)];
            list.Add(new NetworkLog
            {
                TargetIp             = tpl.ip,
                ScanType             = ScanType.Resolve,
                Result               = $"{tpl.host} → {tpl.ip}",
                ExecutedByEmployeeId = adminId,
                TimestampUtc         = now.AddMinutes(-(i * 23 + 11))
            });
        }
        return list;
    }

    private static List<NetworkLog> BuildUnusualRows(DateTime now, int? adminId, out int count)
    {
        (ScanType scan, string target, string result)[] unusual =
        {
            (ScanType.PortScan, "203.0.113.99",
                "Open: 21, 22, 23, 25, 53, 80, 110, 135, 139, 443, 445, 3306, 3389, 8080 · Closed: 1434"),
            (ScanType.Resolve,  "198.51.100.200",
                "extremely-long-attacker-subdomain-tunnelling-dns-exfil-c2-beacon-channel.attacker.example → 198.51.100.200"),
            (ScanType.Ping,     "203.0.113.250",
                "Reachable · rtt=5234 ms · jitter=1802 ms · packet loss 40%"),
            (ScanType.PortScan, "192.168.1.250",
                "Open: 23, 445, 3389, 5900 · unexpected legacy services on internal segment"),
            (ScanType.Resolve,  "NXDOMAIN",
                "NXDOMAIN after 5 retries · suspicious lookup pattern")
        };
        count = unusual.Length;
        var list = new List<NetworkLog>(unusual.Length);
        for (var i = 0; i < unusual.Length; i++)
        {
            list.Add(new NetworkLog
            {
                TargetIp             = unusual[i].target,
                ScanType             = unusual[i].scan,
                Result               = unusual[i].result,
                ExecutedByEmployeeId = adminId,
                TimestampUtc         = now.AddHours(-(i + 1) * 4 - 20)
            });
        }
        return list;
    }
}
