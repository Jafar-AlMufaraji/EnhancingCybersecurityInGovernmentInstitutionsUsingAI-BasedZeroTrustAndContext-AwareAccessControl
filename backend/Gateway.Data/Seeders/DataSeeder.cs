using AIZTG.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace AIZTG.Data.Seeders;

public sealed class DataSeeder
{
    // Deterministic seed — committee demo must be reproducible.
    private const int SeedValue = 42;

    private readonly AppDbContext _db;
    private readonly SeedRandom   _sr;

    public DataSeeder(AppDbContext db)
    {
        _db = db;
        _sr = new SeedRandom(new Random(SeedValue));
    }

    public async Task<SeedReport> GetReportAsync(CancellationToken ct = default)
        => await BuildReportAsync(ct);

    public async Task<SeedReport> SeedAsync(CancellationToken ct = default)
    {
        if (await _db.Departments.AnyAsync(ct))
            return await BuildReportAsync(ct);

        var refs = new ReferenceDataSeeder(_sr);

        var departments = ReferenceDataSeeder.BuildDepartments();
        await _db.Departments.AddRangeAsync(departments, ct);
        await _db.SaveChangesAsync(ct);

        var employees = new EmployeeSeeder(_sr).Build(departments);
        await _db.Employees.AddRangeAsync(employees, ct);
        await _db.SaveChangesAsync(ct);

        var devices = new DeviceSeeder(_sr).Build(employees);
        await _db.Devices.AddRangeAsync(devices, ct);
        await _db.SaveChangesAsync(ct);

        var documents   = new DocumentSeeder(_sr).Build(departments);
        var policyRules = ReferenceDataSeeder.BuildPolicyRules();
        var threatIps   = refs.BuildThreatIps();

        await _db.Documents.AddRangeAsync(documents, ct);
        await _db.PolicyRules.AddRangeAsync(policyRules, ct);
        await _db.ThreatIps.AddRangeAsync(threatIps, ct);
        await _db.SaveChangesAsync(ct);

        var loginLogs = new LoginLogSeeder(_sr).Build(employees, devices, threatIps);
        await _db.LoginLogs.AddRangeAsync(loginLogs, ct);
        await _db.SaveChangesAsync(ct);

        return await BuildReportAsync(ct);
    }

    private async Task<SeedReport> BuildReportAsync(CancellationToken ct)
    {
        var normalLogs  = await _db.LoginLogs.CountAsync(l => !l.IsLabeledAnomaly, ct);
        var anomalyLogs = await _db.LoginLogs.CountAsync(l => l.IsLabeledAnomaly, ct);
        var lowIps      = await _db.ThreatIps.CountAsync(t => t.Severity == Severity.Low, ct);
        var mediumIps   = await _db.ThreatIps.CountAsync(t => t.Severity == Severity.Medium, ct);
        var highIps     = await _db.ThreatIps.CountAsync(t => t.Severity == Severity.High, ct);
        var criticalIps = await _db.ThreatIps.CountAsync(t => t.Severity == Severity.Critical, ct);

        return new SeedReport(
            Departments:    await _db.Departments.CountAsync(ct),
            Employees:      await _db.Employees.CountAsync(ct),
            Devices:        await _db.Devices.CountAsync(ct),
            Documents:      await _db.Documents.CountAsync(ct),
            PolicyRules:    await _db.PolicyRules.CountAsync(ct),
            LoginLogs:      normalLogs + anomalyLogs,
            NormalLogs:     normalLogs,
            AnomalyLogs:    anomalyLogs,
            ThreatIps:      lowIps + mediumIps + highIps + criticalIps,
            ThreatLow:      lowIps,
            ThreatMedium:   mediumIps,
            ThreatHigh:     highIps,
            ThreatCritical: criticalIps);
    }
}
