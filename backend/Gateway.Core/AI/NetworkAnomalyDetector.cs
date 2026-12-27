using AIZTG.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.ML;
using Microsoft.ML.Data;
using Microsoft.ML.Trainers;

namespace AIZTG.Core.AI;

public sealed class NetworkAnomalyDetector : INetworkAnomalyDetector
{
    // Heuristic anomaly label threshold — used for AUC evaluation only, not training.
    // Rows exceeding any of these bounds are tagged Label=0 (ML.NET anomaly-class convention, ADR 005).
    private const int    HeuristicOpenPortsMax   = 10;
    private const int    HeuristicResultLengthMax = 200;

    // RandomizedPCA needs at least a handful of rows — below this we refuse to train rather than
    // crash with an opaque ML.NET exception. Caller should seed NetworkLogs (seed-network / seed-demo) first.
    private const int    MinRowsToTrain = 10;

    private readonly IServiceScopeFactory _scopes;
    private readonly MLContext _mlContext = new(seed: 42);
    private ITransformer? _model;
    private PredictionEngine<NetworkFeatures, NetworkPrediction>? _engine;

    public NetworkAnomalyDetector(IServiceScopeFactory scopes) => _scopes = scopes;

    public bool IsLoaded => _model is not null && _engine is not null;

    public void Load(string modelPath)
    {
        if (!File.Exists(modelPath)) return;

        try
        {
            using var stream = File.OpenRead(modelPath);
            var loaded = _mlContext.Model.Load(stream, out _);
            _engine    = _mlContext.Model.CreatePredictionEngine<NetworkFeatures, NetworkPrediction>(loaded);
            _model     = loaded;
        }
        catch (Exception ex) when (ex is ArgumentOutOfRangeException or InvalidOperationException)
        {
            _model = null; _engine = null;
            Console.WriteLine($"[NML   ] Stale network model ignored ({ex.GetType().Name}). Run 'train-network-ml'.");
        }
    }

    public async Task<TrainingReport> TrainAsync(string modelPath, CancellationToken ct = default)
    {
        var startedAt = DateTime.UtcNow;

        await using var scope = _scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var logs = await db.NetworkLogs.AsNoTracking().OrderBy(l => l.Id).ToListAsync(ct);
        var featureSet = logs.Select(NetworkFeatureExtractor.Build).ToList();

        if (featureSet.Count < MinRowsToTrain)
            throw new InvalidOperationException(
                $"NetworkAnomalyDetector needs at least {MinRowsToTrain} NetworkLog rows to train " +
                $"(found {featureSet.Count}). Run 'seed-network' or 'seed-demo' first.");

        var options = new RandomizedPcaTrainer.Options
        {
            FeatureColumnName = "Features",
            Rank              = 4,
            Oversampling      = 20,
            Seed              = 42
        };

        var pipeline = _mlContext.Transforms.Concatenate("Features",
                nameof(NetworkFeatures.HourOfDay),
                nameof(NetworkFeatures.ScanTypeOrdinal),
                nameof(NetworkFeatures.TargetFirstOctet),
                nameof(NetworkFeatures.ResultLength),
                nameof(NetworkFeatures.OpenPortCount),
                nameof(NetworkFeatures.ClosedPortCount),
                nameof(NetworkFeatures.IsSuccess))
            .Append(_mlContext.Transforms.NormalizeMeanVariance("Features"))
            .Append(_mlContext.AnomalyDetection.Trainers.RandomizedPca(options));

        var trainDataView = _mlContext.Data.LoadFromEnumerable(featureSet);
        var model         = pipeline.Fit(trainDataView);

        var labeledEval = featureSet.Select(f => new LabeledFeatures(f, IsHeuristicAnomaly(f))).ToList();
        var evalData    = _mlContext.Data.LoadFromEnumerable(labeledEval);
        var predictions = model.Transform(evalData);
        var metrics     = _mlContext.AnomalyDetection.Evaluate(predictions, labelColumnName: "Label");

        using (var stream = File.Create(modelPath))
            _mlContext.Model.Save(model, trainDataView.Schema, stream);

        Load(modelPath);

        return new TrainingReport(
            TrainingRows:                      featureSet.Count,
            EvalRows:                          labeledEval.Count,
            AreaUnderRocCurve:                 metrics.AreaUnderRocCurve,
            DetectionRateAtFalsePositiveCount: metrics.DetectionRateAtFalsePositiveCount,
            TrainingDuration:                  DateTime.UtcNow - startedAt,
            ModelPath:                         modelPath);
    }

    public NetworkPrediction Predict(NetworkFeatures features)
    {
        if (!IsLoaded) return new NetworkPrediction { Score = 0, IsOutlier = false };
        return _engine!.Predict(features);
    }

    private static bool IsHeuristicAnomaly(NetworkFeatures f)
        => f.OpenPortCount  > HeuristicOpenPortsMax
        || f.ResultLength   > HeuristicResultLengthMax
        || f.IsSuccess      == 0f;

    // ML.NET evaluator Label convention: 0 = anomaly, 1 = normal (ADR 005).
    private sealed record LabeledFeatures
    {
        public float HourOfDay        { get; set; }
        public float ScanTypeOrdinal  { get; set; }
        public float TargetFirstOctet { get; set; }
        public float ResultLength     { get; set; }
        public float OpenPortCount    { get; set; }
        public float ClosedPortCount  { get; set; }
        public float IsSuccess        { get; set; }
        public float Label            { get; set; }

        public LabeledFeatures() { }
        public LabeledFeatures(NetworkFeatures f, bool isAnomaly)
        {
            HourOfDay        = f.HourOfDay;
            ScanTypeOrdinal  = f.ScanTypeOrdinal;
            TargetFirstOctet = f.TargetFirstOctet;
            ResultLength     = f.ResultLength;
            OpenPortCount    = f.OpenPortCount;
            ClosedPortCount  = f.ClosedPortCount;
            IsSuccess        = f.IsSuccess;
            Label            = isAnomaly ? 0f : 1f;
        }
    }
}
