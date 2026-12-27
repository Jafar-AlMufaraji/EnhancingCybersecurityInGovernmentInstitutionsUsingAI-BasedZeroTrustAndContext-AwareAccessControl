using System.Diagnostics;
using AIZTG.Data;
using AIZTG.Data.Seeders;
using Microsoft.EntityFrameworkCore;

namespace AIZTG.ConsoleTest.Scenarios;

public sealed class Phase1SeedScenario
{
    private readonly AppDbContext _db;
    private readonly DataSeeder _seeder;

    public Phase1SeedScenario(AppDbContext db, DataSeeder seeder)
    {
        _db = db;
        _seeder = seeder;
    }

    public async Task RunAsync(CancellationToken ct = default)
    {
        var sw = Stopwatch.StartNew();
        var dbPath = _db.Database.GetDbConnection().DataSource;

        Console.WriteLine($"[SEED]   Creating database {dbPath}");
        await _db.Database.EnsureCreatedAsync(ct);
        Console.WriteLine("[SEED]   Schema created");

        var report = await _seeder.SeedAsync(ct);
        sw.Stop();

        PrintReport(report);
        Console.WriteLine($"[SEED]   Complete in {sw.ElapsedMilliseconds}ms");
    }

    public async Task VerifyAsync(CancellationToken ct = default)
    {
        Console.WriteLine("[VERIFY] Counting rows");
        var report = await _seeder.GetReportAsync(ct);
        PrintReport(report);
    }

    private static void PrintReport(SeedReport r)
    {
        Console.WriteLine($"[SEED]   Departments:     {r.Departments}");
        Console.WriteLine($"[SEED]   Employees:       {r.Employees}");
        Console.WriteLine($"[SEED]   Devices:         {r.Devices}");
        Console.WriteLine($"[SEED]   Documents:       {r.Documents}");
        Console.WriteLine($"[SEED]   PolicyRules:     {r.PolicyRules}");
        Console.WriteLine($"[SEED]   LoginLogs:       {r.LoginLogs} (normal={r.NormalLogs}, anomalous={r.AnomalyLogs})");
        Console.WriteLine($"[SEED]   ThreatIps:       {r.ThreatIps} (L={r.ThreatLow} M={r.ThreatMedium} H={r.ThreatHigh} C={r.ThreatCritical})");
    }
}
