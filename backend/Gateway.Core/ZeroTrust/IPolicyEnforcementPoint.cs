using AIZTG.Core.Models;

namespace AIZTG.Core.ZeroTrust;

public interface IPolicyEnforcementPoint
{
    /// <summary>
    /// نقطة الدخول الموحّدة لأي طلب وصول. ترفع الطلب إلى PE لاتخاذ القرار ثم تمرّر
    /// القرار إلى PA للتنفيذ. تعيد النتيجة النهائية إلى الواجهة.
    /// Single entry point for any access request. Evaluates via PE, enforces via PA, returns result.
    /// </summary>
    Task<PolicyEnforcementResult> EvaluateAsync(AccessContext ctx, CancellationToken ct = default);
}
