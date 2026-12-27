using AIZTG.Core.Models;
using AIZTG.Core.Security;
using AIZTG.Core.ZeroTrust;
using AIZTG.Data;
using AIZTG.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace AIZTG.ConsoleTest.Scenarios;

public sealed class Phase2DenyScenario
{
    private readonly AppDbContext            _db;
    private readonly IAuthService            _auth;
    private readonly IPolicyEnforcementPoint _pep;

    public Phase2DenyScenario(AppDbContext db, IAuthService auth, IPolicyEnforcementPoint pep)
    {
        _db = db; _auth = auth; _pep = pep;
    }

    public async Task<int> RunAsync(CancellationToken ct = default)
    {
        var emp = await _db.Employees.AsNoTracking()
            .Where(e => e.Role == EmployeeRole.Manager)
            .OrderBy(e => e.Id).FirstAsync(ct);

        var criticalIp = await _db.ThreatIps.AsNoTracking()
            .Where(t => t.Severity == Severity.Critical)
            .Select(t => t.IpAddress).FirstAsync(ct);

        var password = $"Seed@Emp{emp.Id}";
        var now      = DateTime.UtcNow;

        ScenarioTrace.AuthAttempt(emp.Username, criticalIp);
        var auth = await _auth.AuthenticateAsync(emp.Username, password, criticalIp, ct);
        if (!auth.CredentialsValid)
        {
            ScenarioTrace.AuthFail(auth.FailureReason ?? "?");
            return 1;
        }
        ScenarioTrace.AuthSuccess(auth.EmployeeId!.Value);

        var ctx = new AccessContext(
            EmployeeId:        emp.Id,
            Username:          emp.Username,
            ClientIp:          criticalIp,
            DeviceFingerprint: "any-fingerprint",
            DeviceId:          null,
            TimestampUtc:      now,
            UserAgent:         "ConsoleTest/Deny");

        ScenarioTrace.PepEvaluating(ctx.TimestampUtc);
        var result = await _pep.EvaluateAsync(ctx, ct);

        ScenarioTrace.PeThreatCheck($"Critical ({criticalIp})");
        ScenarioTrace.PeScores(result.Decision.Breakdown);
        ScenarioTrace.PeDecision(result.Decision.Kind, result.Decision.DenyReason);

        ScenarioTrace.Assert(result.Kind == AccessDecisionKind.Deny, "decision is Deny");
        if (result.DenyMessage is not null) ScenarioTrace.PaDeny(result.DenyMessage);

        var anomaly = await _db.AnomalyEvents.AsNoTracking()
            .Where(a => a.Kind == AnomalyKind.PolicyDenied && a.SourceIp == criticalIp)
            .OrderByDescending(a => a.DetectedAtUtc).FirstOrDefaultAsync(ct);
        ScenarioTrace.Assert(anomaly is not null, "AnomalyEvent row written for critical-IP deny");

        return result.Kind == AccessDecisionKind.Deny && anomaly is not null ? 0 : 1;
    }
}
