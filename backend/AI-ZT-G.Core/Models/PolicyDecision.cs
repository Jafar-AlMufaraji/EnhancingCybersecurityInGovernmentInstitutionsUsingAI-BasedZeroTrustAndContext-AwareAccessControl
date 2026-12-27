namespace AIZTG.Core.Models;

/// <summary>
/// Output of IPolicyEngine.DecideAsync. Passed to IPolicyAdministrator for enforcement.
/// </summary>
public sealed record PolicyDecision(
    AccessDecisionKind   Kind,
    TrustScoreBreakdown  Breakdown,
    string?              DenyReason,
    Guid                 RequestId);
