using Microsoft.ML.Data;

namespace AIZTG.Core.AI;

/// <summary>
/// ML.NET input row for the network anomaly detector. Record with mutable properties —
/// ML.NET's reflection-based schema inference needs public getters + setters.
/// Field order defines the feature vector; do not reorder without retraining.
/// </summary>
public sealed record NetworkFeatures
{
    [LoadColumn(0)] public float HourOfDay        { get; set; }
    [LoadColumn(1)] public float ScanTypeOrdinal  { get; set; }
    [LoadColumn(2)] public float TargetFirstOctet { get; set; }
    [LoadColumn(3)] public float ResultLength     { get; set; }
    [LoadColumn(4)] public float OpenPortCount    { get; set; }
    [LoadColumn(5)] public float ClosedPortCount  { get; set; }
    [LoadColumn(6)] public float IsSuccess        { get; set; }
}
