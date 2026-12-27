using Microsoft.ML.Data;

namespace AIZTG.Core.AI;

/// <summary>
/// ML.NET input row. Record with mutable properties: ML.NET's reflection-based schema inference
/// requires public getters + setters for `LoadFromEnumerable` / `CreatePredictionEngine`.
/// </summary>
public sealed record AnomalyFeatures
{
    [LoadColumn(0)] public float HourOfDay        { get; set; }
    [LoadColumn(1)] public float DayOfWeek        { get; set; }
    [LoadColumn(2)] public float IpHashBucket     { get; set; }
    [LoadColumn(3)] public float DeviceIdNumeric  { get; set; }
    [LoadColumn(4)] public float PrevFailCount24h { get; set; }
}
