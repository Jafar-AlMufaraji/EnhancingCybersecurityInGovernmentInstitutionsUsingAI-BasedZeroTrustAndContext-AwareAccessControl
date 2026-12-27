using AIZTG.Core.AI;
using AIZTG.Core.Models;
using AIZTG.Core.TrustScore;
using AIZTG.Core.ZeroTrust.PIPs;
using AIZTG.Data;
using AIZTG.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace AIZTG.ConsoleTest.Scenarios;

public sealed class Phase3BehaviorMlScenario
{
    private readonly AppDbContext     _db;
    private readonly IBehaviorPIP     _behavior;
    private readonly IAnomalyDetector _detector;
    private readonly PolicyWeights    _weights;

    public Phase3BehaviorMlScenario(
        AppDbContext db, IBehaviorPIP behavior, IAnomalyDetector detector, PolicyWeights weights)
    {
        _db = db; _behavior = behavior; _detector = detector; _weights = weights;
    }

    public async Task<int> RunAsync(CancellationToken ct = default)
    {
        ScenarioTrace.Ml($"detector.IsLoaded = {_detector.IsLoaded}");
        if (!_detector.IsLoaded)
        {
            ScenarioTrace.Ml("No model loaded — run 'train-ml' first. Score will be rule-only.");
        }

        var emp = await _db.Employees.AsNoTracking()
            .Where(e => e.Role == EmployeeRole.Manager).OrderBy(e => e.Id).FirstAsync(ct);
        var device = await _db.Devices.AsNoTracking().FirstAsync(d => d.EmployeeId == emp.Id, ct);

        var normalCtx = new AccessContext(
            EmployeeId: emp.Id, Username: emp.Username,
            ClientIp: "10.0.0.1", DeviceFingerprint: device.DeviceFingerprint,
            DeviceId: device.Id.ToString(),
            TimestampUtc: DateTime.UtcNow.Date.AddHours(10),
            UserAgent: "ConsoleTest/BehaviorMl");

        var anomalousCtx = normalCtx with
        {
            ClientIp          = "198.51.100.77",
            DeviceFingerprint = "fresh-unknown-device-xyz",
            TimestampUtc      = DateTime.UtcNow.Date.AddHours(3)  // 03:00 UTC
        };

        var normal    = await _behavior.EvaluateAsync(new BehaviorQuery(emp.Id, normalCtx), ct);
        var anomalous = await _behavior.EvaluateAsync(new BehaviorQuery(emp.Id, anomalousCtx), ct);

        ScenarioTrace.Ml($"Normal    → rule={normal.RuleScore:0.0}  ml={FormatMl(normal.MlScore)}  blended={normal.Blended:0.0}");
        ScenarioTrace.Ml($"Anomalous → rule={anomalous.RuleScore:0.0}  ml={FormatMl(anomalous.MlScore)}  blended={anomalous.Blended:0.0}");
        ScenarioTrace.Ml($"Blend weights: rules={_weights.MlBlendRules:0.00}  model={_weights.MlBlendModel:0.00}");

        ScenarioTrace.Assert(normal.Blended > anomalous.Blended,
            $"normal > anomalous ({normal.Blended:0.0} > {anomalous.Blended:0.0})");
        ScenarioTrace.Assert(normal.Blended >= 60 && normal.Blended <= 100, "normal blended score in [60,100]");

        return (normal.Blended > anomalous.Blended && normal.Blended >= 60) ? 0 : 1;
    }

    private static string FormatMl(double v) => double.IsNaN(v) ? "n/a" : v.ToString("0.0");
}
