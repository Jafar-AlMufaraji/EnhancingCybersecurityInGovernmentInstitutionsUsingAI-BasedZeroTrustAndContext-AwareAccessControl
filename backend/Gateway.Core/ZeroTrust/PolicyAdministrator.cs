using AIZTG.Core.Models;
using AIZTG.Core.Security;
using AIZTG.Data;
using AIZTG.Data.Entities;

namespace AIZTG.Core.ZeroTrust;

public sealed class PolicyAdministrator : IPolicyAdministrator
{
    // Deny score buckets → AnomalyEvent severity.
    // Every Deny produces an audit row (OWASP A09 — never lose a denied-access event).
    private const double CriticalDenyScore = 15.0;
    private const double HighDenyScore     = 30.0;

    private readonly ISessionManager _sessions;
    private readonly IOtpService     _otp;
    private readonly AppDbContext    _db;

    public PolicyAdministrator(
        ISessionManager sessions, IOtpService otp, AppDbContext db)
    {
        _sessions = sessions;
        _otp      = otp;
        _db       = db;
    }

    public async Task<PolicyEnforcementResult> EnforceAsync(
        PolicyDecision decision, AccessContext ctx, CancellationToken ct = default)
        => decision.Kind switch
        {
            AccessDecisionKind.Allow => await AllowAsync(decision, ctx, ct),
            AccessDecisionKind.Mfa   => await MfaAsync(decision, ctx, ct),
            AccessDecisionKind.Deny  => await DenyAsync(decision, ctx, ct),
            _ => throw new InvalidOperationException($"Unknown decision kind: {decision.Kind}")
        };

    private async Task<PolicyEnforcementResult> AllowAsync(
        PolicyDecision d, AccessContext ctx, CancellationToken ct)
    {
        var token = await _sessions.CreateAsync(ctx.EmployeeId, ct);
        return new PolicyEnforcementResult(
            AccessDecisionKind.Allow, d, token, null, null, null);
    }

    private async Task<PolicyEnforcementResult> MfaAsync(
        PolicyDecision d, AccessContext ctx, CancellationToken ct)
    {
        var issued = await _otp.IssueAsync(ctx.EmployeeId, ct);
        return new PolicyEnforcementResult(
            AccessDecisionKind.Mfa, d, null, issued.ChallengeToken, issued.CodeForPoC, null);
    }

    private async Task<PolicyEnforcementResult> DenyAsync(
        PolicyDecision d, AccessContext ctx, CancellationToken ct)
    {
        _db.AnomalyEvents.Add(new AnomalyEvent
        {
            EmployeeId    = ctx.EmployeeId == 0 ? null : ctx.EmployeeId,
            Kind          = AnomalyKind.PolicyDenied,
            Severity      = SeverityFor(d.Breakdown.Final),
            Evidence      = d.Breakdown.Reasoning,
            SourceIp      = ctx.ClientIp,
            DetectedAtUtc = DateTime.UtcNow
        });
        await _db.SaveChangesAsync(ct);

        return new PolicyEnforcementResult(
            AccessDecisionKind.Deny, d, null, null, null,
            d.DenyReason ?? "Access denied by policy");
    }

    private static Severity SeverityFor(double final)
        => final < CriticalDenyScore ? Severity.Critical
         : final < HighDenyScore     ? Severity.High
         : Severity.Medium;
}
