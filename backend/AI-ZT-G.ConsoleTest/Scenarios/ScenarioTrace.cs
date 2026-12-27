using AIZTG.Core.Models;

namespace AIZTG.ConsoleTest.Scenarios;

internal static class ScenarioTrace
{
    public static void AuthAttempt(string user, string ip)
        => Log("AUTH", $"{user}  login attempt (ip={ip})");

    public static void AuthSuccess(int empId)
        => Log("AUTH", $"Credentials valid, employeeId={empId}");

    public static void AuthFail(string reason)
        => Log("AUTH", $"Credentials rejected — {reason}");

    public static void PepEvaluating(DateTime utc)
        => Log("PEP",  $"{utc:yyyy-MM-ddTHH:mm:ssZ}  Evaluating access");

    public static void PeThreatCheck(string label)
        => Log("PE",   $"Threat-IP check: {label}");

    public static void PeScores(TrustScoreBreakdown b)
        => Log("PE",   $"Id={b.Identity:0} Dev={b.Device:0} Loc={b.Location:0} " +
                       $"Time={b.Time:0} Beh={b.Behavior:0} Pen={b.RiskPenalty:0} → Final={b.Final:0.0}");

    public static void PeDecision(AccessDecisionKind kind, string? reason = null)
        => Log("PE",   reason is null ? $"Decision: {kind}" : $"Decision: {kind} — {reason}");

    public static void PaSession(SessionToken token)
        => Log("PA",   $"Session created: {Prefix(token.SessionId)} " +
                       $"(idle {token.IdleExpiresAtUtc:HH:mm} / absolute {token.AbsoluteExpiresAtUtc:HH:mm})");

    public static void PaOtp(string challengeToken)
        => Log("PA",   $"OTP issued (challenge={challengeToken[..8]}...) — code delivered out-of-band");

    // SIMULATED for PoC — production sends OTP via SMS gateway (Twilio / local provider) and never logs the code.
    // This method is only called by ConsoleTest to demonstrate the round-trip works. Not a production log path.
    public static void SimOtpCode(string otpCode)
        => Log("SIM",  $"PoC OTP display: code={otpCode}  (in production this is sent via SMS, never logged)");

    public static void PaDeny(string? msg)
        => Log("PA",   $"Access denied — {msg}");

    public static void Assert(bool ok, string label)
        => Log(ok ? "PASS" : "FAIL", label);

    public static void Ml(string message)  => Log("ML",  message);
    public static void Net(string message) => Log("NET", message);
    public static void Ids(string message) => Log("IDS", message);

    private static void Log(string component, string message)
        => Console.WriteLine($"[{component,-6}] {message}");

    private static string Prefix(Guid g) => g.ToString("N")[..8] + "...";
}
