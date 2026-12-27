namespace AIZTG.Core.Network;

public interface IPingService
{
    /// <summary>
    /// يرسل ICMP ping إلى العنوان المحدّد مع انتهاء مهلة 1000ms افتراضياً، ويسجّل النتيجة في NetworkLogs.
    /// </summary>
    Task<PingResult> PingAsync(string host, int timeoutMs = 1000, CancellationToken ct = default);
}
