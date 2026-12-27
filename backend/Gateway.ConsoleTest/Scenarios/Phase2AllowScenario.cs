using AIZTG.Core.Models;
using AIZTG.Core.Security;
using AIZTG.Core.ZeroTrust;
using AIZTG.Data;
using AIZTG.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace AIZTG.ConsoleTest.Scenarios;

public sealed class Phase2AllowScenario
{
    private readonly AppDbContext              _db;
    private readonly IAuthService              _auth;
    private readonly IPolicyEnforcementPoint   _pep;

    public Phase2AllowScenario(AppDbContext db, IAuthService auth, IPolicyEnforcementPoint pep)
    {
        _db = db; _auth = auth; _pep = pep;
    }

    public async Task<int> RunAsync(CancellationToken ct = default)
    {
        var emp = await _db.Employees.AsNoTracking()
            .Where(e => e.Role == EmployeeRole.Manager)
            .OrderBy(e => e.Id).FirstAsync(ct);
        var device = await _db.Devices.AsNoTracking()
            .FirstAsync(d => d.EmployeeId == emp.Id, ct);

        // Replay a real non-anomalous login for this employee so the ML feature vector is
        // guaranteed in-distribution. Avoids the blended score sliding into the MFA band on
        // an otherwise-normal synthetic context.
        // Pick a normal, successful, weekday working-hours login. Materialize first then filter
        // in-memory because SQLite cannot translate DateTime.DayOfWeek; we filter by actual
        // TimestampUtc so the ML feature vector is guaranteed in-distribution.
        var candidates = await _db.LoginLogs.AsNoTracking()
            .Where(l => l.EmployeeId == emp.Id && !l.IsLabeledAnomaly && l.Success)
            .OrderBy(l => l.TimestampUtc).ToListAsync(ct);
        var replay = candidates.First(l =>
            l.TimestampUtc.DayOfWeek is DayOfWeek.Sunday or DayOfWeek.Monday
                or DayOfWeek.Tuesday or DayOfWeek.Wednesday or DayOfWeek.Thursday
            && l.TimestampUtc.Hour is >= 8 and <= 16);

        var password = $"Seed@Emp{emp.Id}";
        var ip       = replay.ClientIp;
        var today    = replay.TimestampUtc;

        ScenarioTrace.AuthAttempt(emp.Username, ip);
        var auth = await _auth.AuthenticateAsync(emp.Username, password, ip, ct);
        if (!auth.CredentialsValid)
        {
            ScenarioTrace.AuthFail(auth.FailureReason ?? "?");
            return 1;
        }
        ScenarioTrace.AuthSuccess(auth.EmployeeId!.Value);

        var ctx = new AccessContext(
            EmployeeId:         emp.Id,
            Username:           emp.Username,
            ClientIp:           ip,
            DeviceFingerprint:  replay.DeviceFingerprint,
            DeviceId:           device.Id.ToString(),
            TimestampUtc:       today,
            UserAgent:          "ConsoleTest/Allow");

        ScenarioTrace.PepEvaluating(ctx.TimestampUtc);
        var result = await _pep.EvaluateAsync(ctx, ct);

        ScenarioTrace.PeThreatCheck("none");
        ScenarioTrace.PeScores(result.Decision.Breakdown);
        ScenarioTrace.PeDecision(result.Decision.Kind);

        return AssertAllow(result);
    }

    private static int AssertAllow(PolicyEnforcementResult r)
    {
        ScenarioTrace.Assert(r.Kind == AccessDecisionKind.Allow, $"decision is Allow (got {r.Kind})");
        ScenarioTrace.Assert(r.Session is not null,               "session issued");
        if (r.Session is not null) ScenarioTrace.PaSession(r.Session);
        return r.Kind == AccessDecisionKind.Allow && r.Session is not null ? 0 : 1;
    }

    // Returns the most-recent Sun–Thu date (Iraq work week) on or before `from`.
    private static DateTime MostRecentWeekday(DateTime from)
    {
        var d = from;
        while (d.DayOfWeek is DayOfWeek.Friday or DayOfWeek.Saturday)
            d = d.AddDays(-1);
        return d;
    }
}
