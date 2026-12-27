using Microsoft.ML.Data;

namespace AIZTG.Core.AI;

/// <summary>
/// ML.NET output row for RandomizedPCA anomaly detection.
/// Score = reconstruction-error-based anomaly score (higher = more anomalous; 0 = perfectly normal).
/// PredictedLabel = ML.NET's built-in threshold decision (~0.5).
/// </summary>
public sealed record AnomalyPrediction
{
    [ColumnName("Score")]          public float Score          { get; set; }
    [ColumnName("PredictedLabel")] public bool  PredictedLabel { get; set; }
}
