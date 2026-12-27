using AIZTG.Core.AI;
using AIZTG.Core.Models;
using AIZTG.Core.TrustScore;
using AIZTG.Data;
using Microsoft.EntityFrameworkCore;

namespace AIZTG.Core.ZeroTrust.PIPs;

public sealed class BehaviorPIP : IBehaviorPIP
{
    private readonly AppDbContext     _db;
    private readonly IAnomalyDetector _detector;
    private readonly PolicyWeights    _weights;

    public BehaviorPIP(AppDbContext db, IAnomalyDetector detector, PolicyWeights weights)
    {
        _db       = db;
        _detector = detector;
        _weights  = weights;
    }

    public async Task<BehaviorBreakdown> EvaluateAsync(BehaviorQuery input, CancellationToken ct = default)
    {
        var employeeId = input.EmployeeId;

        var recentHours = await _db.LoginLogs.AsNoTracking()
            .Where(l => l.EmployeeId == employeeId && !l.IsLabeledAnomaly)
            .OrderByDescending(l => l.TimestampUtc)
            .Take(50)
            .Select(l => l.HourOfDay)
            .ToListAsync(ct);

        var failThreshold = DateTime.UtcNow.AddHours(-24);
        var prevFails = await _db.LoginLogs.AsNoTracking()
            .CountAsync(l => l.EmployeeId == employeeId && !l.Success && l.TimestampUtc >= failThreshold, ct);

        var ruleScore = ComputeRuleScore(input.Context.TimestampUtc.Hour, recentHours, prevFails);

        if (!_detector.IsLoaded)
            return new BehaviorBreakdown(ruleScore, double.NaN, ruleScore);

        var features = FeatureExtractor.Build(input.Context, prevFails);
        var pred     = _detector.Predict(features);
        // Invert anomaly score: low anomaly ≈ high trust. ML Score is usually [0..≥1]; clamp after mapping.
        var mlScore  = Math.Clamp((1.0 - pred.Score) * 100.0, 0, 100);
        var blended  = Math.Clamp(_weights.MlBlendRules * ruleScore + _weights.MlBlendModel * mlScore, 0, 100);

        return new BehaviorBreakdown(ruleScore, mlScore, blended);
    }

    private static double ComputeRuleScore(int currentHour, List<int> recentHours, int prevFails)
    {
        double score = 70;

        if (recentHours.Count >= 20)
        {
            var modalHour = recentHours.GroupBy(h => h).OrderByDescending(g => g.Count()).First().Key;
            if (Math.Abs(currentHour - modalHour) <= 2) score += 10;
        }

        if (prevFails >= 3)      score -= 20;
        else if (prevFails == 2) score -= 10;

        return Math.Clamp(score, 0, 100);
    }
}
