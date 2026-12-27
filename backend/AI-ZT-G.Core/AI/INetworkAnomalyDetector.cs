using Microsoft.ML.Data;

namespace AIZTG.Core.AI;

public interface INetworkAnomalyDetector
{
    /// <summary>True after a successful <see cref="Load"/> or <see cref="TrainAsync"/>.</summary>
    bool IsLoaded { get; }

    /// <summary>Load an existing network-model.zip. Safe to call when the file is missing or stale.</summary>
    void Load(string modelPath);

    /// <summary>
    /// يدرّب نموذج RandomizedPCA الثاني على سجلات الشبكة (NetworkLogs) ويحفظ النتيجة.
    /// Trains on all NetworkLog rows; AUC derived from heuristic labels (parametric extremes)
    /// for evaluation only — the model itself is unsupervised.
    /// </summary>
    Task<TrainingReport> TrainAsync(string modelPath, CancellationToken ct = default);

    /// <summary>Predicts reconstruction-error-based anomaly score for a single network event.</summary>
    NetworkPrediction Predict(NetworkFeatures features);
}

/// <summary>
/// ML.NET output row. Mutable properties required for reflection-based schema binding.
/// </summary>
public sealed record NetworkPrediction
{
    [ColumnName("Score")]          public float Score     { get; set; }
    [ColumnName("PredictedLabel")] public bool  IsOutlier { get; set; }
}
