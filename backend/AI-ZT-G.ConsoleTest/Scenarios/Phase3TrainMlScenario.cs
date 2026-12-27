using AIZTG.Core.AI;

namespace AIZTG.ConsoleTest.Scenarios;

public sealed class Phase3TrainMlScenario
{
    private readonly IAnomalyDetector _detector;

    public Phase3TrainMlScenario(IAnomalyDetector detector) => _detector = detector;

    public async Task<int> RunAsync(string modelPath, CancellationToken ct = default)
    {
        ScenarioTrace.Ml($"Training RandomizedPCA (seed=42, rank=4, oversampling=20, mean/var normalized)");
        var report = await _detector.TrainAsync(modelPath, ct);

        ScenarioTrace.Ml($"Train rows: {report.TrainingRows} · Eval rows: {report.EvalRows}");
        ScenarioTrace.Ml($"AUC: {report.AreaUnderRocCurve:0.000}  ·  DR@FPC: {report.DetectionRateAtFalsePositiveCount:0.000}");
        ScenarioTrace.Ml($"Duration: {report.TrainingDuration.TotalMilliseconds:0} ms");
        ScenarioTrace.Ml($"Model saved: {report.ModelPath}");

        var meta = new ModelMeta(report.AreaUnderRocCurve, DateTime.UtcNow, report.TrainingRows);
        ModelMetaStore.Write(report.ModelPath, meta);
        ScenarioTrace.Ml($"Meta sidecar: {report.ModelPath}.meta.json");

        var auc = report.AreaUnderRocCurve;
        ScenarioTrace.Assert(auc >= 0.60, $"AUC ≥ 0.60 (got {auc:0.000}) — PoC threshold");
        ScenarioTrace.Assert(File.Exists(report.ModelPath), "model.zip written to disk");
        ScenarioTrace.Assert(File.Exists(report.ModelPath + ".meta.json"), "meta sidecar written");
        ScenarioTrace.Assert(_detector.IsLoaded, "detector is loaded after training");

        return auc >= 0.60
               && File.Exists(report.ModelPath)
               && File.Exists(report.ModelPath + ".meta.json")
               && _detector.IsLoaded ? 0 : 1;
    }
}
