using AIZTG.Core.Models;
using AIZTG.Core.Security;
using AIZTG.Core.ZeroTrust;
using AIZTG.Data;
using AIZTG.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace AIZTG.ConsoleTest.Scenarios;

public sealed class Phase2MfaScenario
{
    private readonly AppDbContext            _db;
    private readonly IAuthService            _auth;
    private readonly IPolicyEnforcementPoint _pep;
    private readonly IOtpService             _otp;
    private readonly ISessionManager         _sessions;

    public Phase2MfaScenario(
        AppDbContext db, IAuthService auth, IPolicyEnforcementPoint pep,
        IOtpService otp, ISessionManager sessions)
    {
        _db = db; _auth = auth; _pep = pep; _otp = otp; _sessions = sessions;
    }

    public async Task<int> RunAsync(CancellationToken ct = default)
    {
        var emp = await _db.Employees.AsNoTracking()
            .Where(e => e.Role == EmployeeRole.Manager)
            .OrderBy(e => e.Id).FirstAsync(ct);

        var password    = $"Seed@Emp{emp.Id}";
        var ip          = "10.0.0.1";
        var unknownFp   = "unknown-device-" + Guid.NewGuid().ToString("N")[..8];
        // 21:00 — late but not deep-night; off-hours weekday keeps Time=60 (not 10), giving
        // a cleaner MFA-band margin so boundary variance in the ML blend doesn't flip to Deny.
        var lateNight   = DateTime.UtcNow.Date.AddHours(21);

        ScenarioTrace.AuthAttempt(emp.Username, ip);
        var auth = await _auth.AuthenticateAsync(emp.Username, password, ip, ct);
        if (!auth.CredentialsValid)
        {
            ScenarioTrace.AuthFail(auth.FailureReason ?? "?");
            return 1;
        }
        ScenarioTrace.AuthSuccess(auth.EmployeeId!.Value);

        var ctx = new AccessContext(
            EmployeeId:        emp.Id,
            Username:          emp.Username,
            ClientIp:          ip,
            DeviceFingerprint: unknownFp,
            DeviceId:          null,
            TimestampUtc:      lateNight,
            UserAgent:         "ConsoleTest/Mfa");

        ScenarioTrace.PepEvaluating(ctx.TimestampUtc);
        var result = await _pep.EvaluateAsync(ctx, ct);

        ScenarioTrace.PeThreatCheck("none");
        ScenarioTrace.PeScores(result.Decision.Breakdown);
        ScenarioTrace.PeDecision(result.Decision.Kind);

        if (result.Kind != AccessDecisionKind.Mfa || result.OtpCodeForPoC is null)
        {
            ScenarioTrace.Assert(false, $"expected Mfa, got {result.Kind}");
            return 1;
        }

        ScenarioTrace.PaOtp(result.OtpChallengeToken!);
        ScenarioTrace.SimOtpCode(result.OtpCodeForPoC);

        var ok = await _otp.VerifyAsync(emp.Id, result.OtpCodeForPoC, ct);
        ScenarioTrace.Assert(ok, "OTP verified successfully");
        if (!ok) return 1;

        var token = await _sessions.CreateAsync(emp.Id, ct);
        ScenarioTrace.PaSession(token);
        return 0;
    }
}
