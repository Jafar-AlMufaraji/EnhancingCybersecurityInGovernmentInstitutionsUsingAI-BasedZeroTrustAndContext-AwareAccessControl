using AIZTG.Core.Models;

namespace AIZTG.Core.ZeroTrust;

public interface IPolicyAdministrator
{
    /// <summary>
    /// ينفّذ قرار PE. Allow → جلسة جديدة. Mfa → تحدّي OTP. Deny → تسجيل حدث شاذ.
    /// Realises the decision: Allow issues a Session, Mfa issues an OTP challenge,
    /// Deny writes an AnomalyEvent when final &lt; 30 and returns a user-facing message.
    /// </summary>
    Task<PolicyEnforcementResult> EnforceAsync(
        PolicyDecision decision,
        AccessContext  ctx,
        CancellationToken ct = default);
}
