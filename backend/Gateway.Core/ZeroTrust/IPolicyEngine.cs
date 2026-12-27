using AIZTG.Core.Models;

namespace AIZTG.Core.ZeroTrust;

public interface IPolicyEngine
{
    /// <summary>
    /// الدماغ. يجمع إشارات PIPs الخمسة ويُشغّل TrustScoreEngine ويُخرج قرار
    /// Allow / Mfa / Deny مع تفصيل الأسباب وسجل كامل في قاعدة البيانات.
    /// Aggregates the 5 PIPs, runs TrustScoreEngine, maps to AccessDecisionKind,
    /// persists AccessRequest + TrustScoreRecord.
    /// </summary>
    Task<PolicyDecision> DecideAsync(AccessContext ctx, CancellationToken ct = default);
}
