namespace AIZTG.Core.AI;

public interface IAnomalyDetector
{
    /// <summary>True after a successful <see cref="Load"/> or <see cref="TrainAsync"/>.</summary>
    bool IsLoaded { get; }

    /// <summary>
    /// يدرّب نموذج RandomizedPCA على سجلات الدخول الطبيعية، ويحفظ الناتج إلى ملف model.zip.
    /// Trains the model on non-anomalous LoginLogs, evaluates AUC on a held-out split + anomalous rows,
    /// persists to <paramref name="modelPath"/>. Returns the training report for console printing.
    /// </summary>
    Task<TrainingReport> TrainAsync(string modelPath, CancellationToken ct = default);

    /// <summary>Loads a previously-saved model from disk. Safe to call multiple times.</summary>
    void Load(string modelPath);

    /// <summary>يحسب احتمال كون النمط شاذاً اعتماداً على مسافة الميزات من الفضاء الجزئي المتعلَّم.</summary>
    AnomalyPrediction Predict(AnomalyFeatures features);
}

public sealed record TrainingReport(
    int      TrainingRows,
    int      EvalRows,
    double   AreaUnderRocCurve,
    double   DetectionRateAtFalsePositiveCount,
    TimeSpan TrainingDuration,
    string   ModelPath);
