using AIZTG.Data;
using AIZTG.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.ML;
using Microsoft.ML.Data;
using Microsoft.ML.Trainers;

namespace AIZTG.Core.AI;

public sealed class AnomalyDetector : IAnomalyDetector
{
    // Singleton lifetime: model + PredictionEngine are loaded once. DbContext is only needed at
    // TrainAsync time, so we take IServiceScopeFactory and open a short-lived scope on demand —
    // avoids capturing a scoped DbContext for the app lifetime.
    private readonly IServiceScopeFactory _scopes;

    private readonly MLContext _mlContext = new(seed: 42);
    private ITransformer? _model;

    // PredictionEngine is NOT thread-safe; ConsoleTest is single-threaded, acceptable for PoC.
    private PredictionEngine<AnomalyFeatures, AnomalyPrediction>? _engine;

    public AnomalyDetector(IServiceScopeFactory scopes) => _scopes = scopes;

    public bool IsLoaded => _model is not null && _engine is not null;

    public void Load(string modelPath)
    {
        if (!File.Exists(modelPath)) return;

        try
        {
            using var stream = File.OpenRead(modelPath);
            var loaded = _mlContext.Model.Load(stream, out _);
            _engine    = _mlContext.Model.CreatePredictionEngine<AnomalyFeatures, AnomalyPrediction>(loaded);
            _model     = loaded;
        }
        catch (Exception ex) when (ex is ArgumentOutOfRangeException or InvalidOperationException)
        {
            // Stale model (schema drift from an older feature set). Leave IsLoaded=false so BehaviorPIP
            // falls back to rules. Demo rehearsal script deletes and retrains via `reset` + `train-ml`.
            _model  = null;
            _engine = null;
            Console.WriteLine($"[ML    ] Stale model ignored ({ex.GetType().Name}). Run 'train-ml' to regenerate.");
        }
    }

    public async Task<TrainingReport> TrainAsync(string modelPath, CancellationToken ct = default)
    {
        var startedAt = DateTime.UtcNow;

        await using var scope = _scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        // OrderBy(Id) makes the train/eval split reproducible independently of EF's row order.
        var logs = await db.LoginLogs.AsNoTracking().OrderBy(l => l.Id).ToListAsync(ct);

        var normal    = logs.Where(l => !l.IsLabeledAnomaly).Select(Map).ToList();
        var anomalous = logs.Where(l =>  l.IsLabeledAnomaly).Select(l => new LabeledFeatures(Map(l), true)).ToList();

        var splitIdx      = (int)(normal.Count * 0.8);
        var trainFeatures = normal.Take(splitIdx).ToList();
        var evalNormal    = normal.Skip(splitIdx).Select(f => new LabeledFeatures(f, false));
        var evalSet       = evalNormal.Concat(anomalous).ToList();

        // Rank=4 on 5 features keeps 80% of variance; residual is 1-D, so normal training points
        // have near-zero anomaly score and anomalies stand out. Rank=3 was too aggressive —
        // it gave every point a large residual and collapsed both classes' scores.
        var options = new RandomizedPcaTrainer.Options
        {
            FeatureColumnName = "Features",
            Rank              = 4,
            Oversampling      = 20,
            Seed              = 42
        };

        var pipeline = _mlContext.Transforms.Concatenate("Features",
                nameof(AnomalyFeatures.HourOfDay),
                nameof(AnomalyFeatures.DayOfWeek),
                nameof(AnomalyFeatures.IpHashBucket),
                nameof(AnomalyFeatures.DeviceIdNumeric),
                nameof(AnomalyFeatures.PrevFailCount24h))
            .Append(_mlContext.Transforms.NormalizeMeanVariance("Features"))
            .Append(_mlContext.AnomalyDetection.Trainers.RandomizedPca(options));

        var trainDataView = _mlContext.Data.LoadFromEnumerable(trainFeatures);
        var model         = pipeline.Fit(trainDataView);

        var evalDataView = _mlContext.Data.LoadFromEnumerable(evalSet);
        var predictions  = model.Transform(evalDataView);
        var metrics      = _mlContext.AnomalyDetection.Evaluate(predictions, labelColumnName: "Label");

        using (var stream = File.Create(modelPath))
            _mlContext.Model.Save(model, trainDataView.Schema, stream);

        Load(modelPath);

        return new TrainingReport(
            TrainingRows:                      trainFeatures.Count,
            EvalRows:                          evalSet.Count,
            AreaUnderRocCurve:                 metrics.AreaUnderRocCurve,
            DetectionRateAtFalsePositiveCount: metrics.DetectionRateAtFalsePositiveCount,
            TrainingDuration:                  DateTime.UtcNow - startedAt,
            ModelPath:                         modelPath);
    }

    public AnomalyPrediction Predict(AnomalyFeatures features)
    {
        if (!IsLoaded) return new AnomalyPrediction { Score = 0, PredictedLabel = false };
        return _engine!.Predict(features);
    }

    // Derive HourOfDay / DayOfWeek from TimestampUtc so training features exactly match what
    // FeatureExtractor.Build produces at inference. The stored HourOfDay / DayOfWeek columns
    // on LoginLog can drift from the actual timestamp (see seeder notes).
    private static AnomalyFeatures Map(LoginLog row) => new()
    {
        HourOfDay        = row.TimestampUtc.Hour,
        DayOfWeek        = (int)row.TimestampUtc.DayOfWeek,
        IpHashBucket     = HashStable(row.ClientIp)          % 32,
        DeviceIdNumeric  = HashStable(row.DeviceFingerprint) % 1000,
        PrevFailCount24h = row.PrevFailCount24h
    };

    private static int HashStable(string s)
    {
        unchecked
        {
            var hash = (uint)2166136261;
            foreach (var c in s) { hash ^= c; hash *= 16777619; }
            return (int)(hash & 0x7FFFFFFF);
        }
    }

    // ML.NET AnomalyDetection.Evaluate requires Label as Single (float) and treats
    // Label=0 as the anomaly class (inverse of typical classification convention).
    private sealed record LabeledFeatures
    {
        public float HourOfDay        { get; set; }
        public float DayOfWeek        { get; set; }
        public float IpHashBucket     { get; set; }
        public float DeviceIdNumeric  { get; set; }
        public float PrevFailCount24h { get; set; }
        public float Label            { get; set; }

        public LabeledFeatures() { }
        public LabeledFeatures(AnomalyFeatures f, bool isAnomaly)
        {
            HourOfDay = f.HourOfDay; DayOfWeek = f.DayOfWeek;
            IpHashBucket = f.IpHashBucket; DeviceIdNumeric = f.DeviceIdNumeric;
            PrevFailCount24h = f.PrevFailCount24h;
            Label = isAnomaly ? 0f : 1f;
        }
    }
}
