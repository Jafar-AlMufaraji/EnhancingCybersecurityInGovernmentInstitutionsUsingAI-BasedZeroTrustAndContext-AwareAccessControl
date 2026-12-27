namespace AIZTG.Core.Models;

/// <summary>
/// Output of IPolicyAdministrator.EnforceAsync.
/// Exactly one of SessionToken / OtpChallengeToken / DenyMessage is populated per Kind.
/// </summary>
public sealed record PolicyEnforcementResult(
    AccessDecisionKind  Kind,
    PolicyDecision      Decision,
    SessionToken?       Session,
    string?             OtpChallengeToken,
    string?             OtpCodeForPoC,
    string?             DenyMessage);
