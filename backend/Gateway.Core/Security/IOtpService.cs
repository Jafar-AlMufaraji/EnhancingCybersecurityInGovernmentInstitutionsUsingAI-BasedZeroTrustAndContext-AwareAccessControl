namespace AIZTG.Core.Security;

public interface IOtpService
{
    /// <summary>
    /// يولّد OTP مكوّن من 6 أرقام باستخدام RandomNumberGenerator ويحفظ هاش SHA-256 في OtpChallenges
    /// مع صلاحية 5 دقائق. يعيد الكود بصيغة خام للعرض في نسخة الـPoC فقط — الإنتاج يرسل عبر SMS.
    /// </summary>
    Task<OtpIssueResult> IssueAsync(int employeeId, CancellationToken ct = default);

    /// <summary>
    /// يتحقق بأمان (constant-time) من OTP خلال 5 دقائق، يضع علامة "مستخدم" عند النجاح فيمنع إعادة الاستخدام.
    /// </summary>
    Task<bool> VerifyAsync(int employeeId, string code, CancellationToken ct = default);
}

/// <summary>
/// SIMULATED for PoC — production returns only the challenge token; the code is sent out-of-band
/// (SMS, push). The PoC returns both so ConsoleTest can print the code and verify round-trip.
/// </summary>
public sealed record OtpIssueResult(string ChallengeToken, string CodeForPoC);
