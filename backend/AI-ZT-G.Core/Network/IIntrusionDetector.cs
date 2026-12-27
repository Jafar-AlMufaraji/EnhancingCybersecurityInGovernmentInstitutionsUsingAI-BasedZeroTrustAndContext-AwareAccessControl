namespace AIZTG.Core.Network;

public interface IIntrusionDetector
{
    /// <summary>
    /// يفحص ثلاث قواعد (BruteForce / PortScan / UnusualTraffic) على النوافذ الزمنية المعرّفة.
    /// يكتب كل كشف كـ AnomalyEvent ويُرجع نسخة للعارض.
    /// </summary>
    Task<IReadOnlyList<IntrusionAlert>> AnalyzeAsync(DateTime windowEndUtc, CancellationToken ct = default);
}
