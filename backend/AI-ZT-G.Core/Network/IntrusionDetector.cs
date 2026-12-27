using AIZTG.Core.AI;
using AIZTG.Data;
using AIZTG.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace AIZTG.Core.Network;

public sealed class IntrusionDetector : IIntrusionDetector
{
    // Window thresholds — tunable via PolicyRules in future; hardcoded for PoC per plan.
    private const int    BruteForceMaxFails           = 5;
    private const int    BruteForceWindowSeconds      = 60;
    private const int    PortScanMaxDistinctHosts     = 10;
    private const int    PortScanWindowSeconds        = 30;
    private const int    UnusualTrafficWindowSeconds  = 300;

    // Network ML anomaly threshold: only flag rows whose reconstruction-error score exceeds this.
    // Calibrated from the full score distribution on a 65-row seeded corpus (60 normal + 5 unusual):
    // normal rows cluster in [0.04, 0.35], anomalous/off-pattern rows land in [0.40, 0.74].
    // Threshold 0.40 separates the clusters and yields ~5 alerts on the seeded data
    // (timeouts, NXDOMAIN, long-hostname exfil, extreme-rtt ping) while missing ~2 of the most
    // subtle unusual rows (inflated-port scan, internal-RDP scan) — those are expected to fall
    // into the rule-based PortScan / ThreatIntel paths instead of ML.
    private const double NetworkMlScoreThreshold = 0.40;
    private const int    NetworkMlWindowHours    = 24;
    private const int    NetworkMlMaxRows        = 100;

    private readonly AppDbContext            _db;
    private readonly INetworkAnomalyDetector _networkMl;

    public IntrusionDetector(AppDbContext db, INetworkAnomalyDetector networkMl)
    {
        _db        = db;
        _networkMl = networkMl;
    }

    public async Task<IReadOnlyList<IntrusionAlert>> AnalyzeAsync(
        DateTime windowEndUtc, CancellationToken ct = default)
    {
        var alerts = new List<IntrusionAlert>();
        alerts.AddRange(await DetectBruteForceAsync(windowEndUtc, ct));
        alerts.AddRange(await DetectPortScanAsync(windowEndUtc, ct));
        alerts.AddRange(await DetectUnusualTrafficAsync(windowEndUtc, ct));
        alerts.AddRange(await DetectMlAnomaliesAsync(windowEndUtc, ct));

        foreach (var a in alerts)
        {
            _db.AnomalyEvents.Add(new AnomalyEvent
            {
                EmployeeId    = a.EmployeeId,
                Kind          = a.Kind,
                Severity      = a.Severity,
                Evidence      = a.Evidence,
                SourceIp      = a.SourceIp,
                DetectedAtUtc = a.DetectedAtUtc
            });
        }
        if (alerts.Count > 0) await _db.SaveChangesAsync(ct);
        return alerts;
    }

    private async Task<IReadOnlyList<IntrusionAlert>> DetectBruteForceAsync(
        DateTime end, CancellationToken ct)
    {
        var start = end.AddSeconds(-BruteForceWindowSeconds);
        var groups = await _db.LoginLogs.AsNoTracking()
            .Where(l => !l.Success && l.TimestampUtc > start && l.TimestampUtc <= end)
            .GroupBy(l => l.ClientIp)
            .Select(g => new { Ip = g.Key, Count = g.Count() })
            .Where(x => x.Count > BruteForceMaxFails)
            .ToListAsync(ct);

        return groups.Select(g => new IntrusionAlert(
            AnomalyKind.BruteForce, Severity.High, g.Ip, null,
            $"{g.Count} failed logins from {g.Ip} in {BruteForceWindowSeconds}s",
            DateTime.UtcNow)).ToList();
    }

    private async Task<IReadOnlyList<IntrusionAlert>> DetectPortScanAsync(
        DateTime end, CancellationToken ct)
    {
        var start = end.AddSeconds(-PortScanWindowSeconds);
        var groups = await _db.NetworkLogs.AsNoTracking()
            .Where(n => n.ScanType == ScanType.PortScan
                     && n.TimestampUtc > start && n.TimestampUtc <= end
                     && n.ExecutedByEmployeeId != null)
            .GroupBy(n => n.ExecutedByEmployeeId!.Value)
            .Select(g => new { EmpId = g.Key, Distinct = g.Select(x => x.TargetIp).Distinct().Count() })
            .Where(x => x.Distinct > PortScanMaxDistinctHosts)
            .ToListAsync(ct);

        return groups.Select(g => new IntrusionAlert(
            AnomalyKind.PortScan, Severity.Medium, null, g.EmpId,
            $"EmployeeId {g.EmpId} scanned {g.Distinct} distinct hosts in {PortScanWindowSeconds}s",
            DateTime.UtcNow)).ToList();
    }

    private async Task<IReadOnlyList<IntrusionAlert>> DetectUnusualTrafficAsync(
        DateTime end, CancellationToken ct)
    {
        var threatIps = await _db.ThreatIps.AsNoTracking()
            .Select(t => t.IpAddress).ToListAsync(ct);
        if (threatIps.Count == 0) return Array.Empty<IntrusionAlert>();

        var start = end.AddSeconds(-UnusualTrafficWindowSeconds);
        var hits = await _db.NetworkLogs.AsNoTracking()
            .Where(n => n.TimestampUtc > start && n.TimestampUtc <= end
                     && threatIps.Contains(n.TargetIp))
            .Select(n => new { n.TargetIp, n.ScanType, n.TimestampUtc })
            .ToListAsync(ct);

        return hits
            .GroupBy(h => new { h.TargetIp, h.ScanType })
            .Select(g => new IntrusionAlert(
                AnomalyKind.UnusualTraffic, Severity.Critical, g.Key.TargetIp, null,
                $"{g.Count()}x {g.Key.ScanType} involving threat IP {g.Key.TargetIp} in last {UnusualTrafficWindowSeconds}s",
                g.Max(h => h.TimestampUtc)))
            .ToList();
    }

    private async Task<IReadOnlyList<IntrusionAlert>> DetectMlAnomaliesAsync(
        DateTime end, CancellationToken ct)
    {
        if (!_networkMl.IsLoaded) return Array.Empty<IntrusionAlert>();

        var start = end.AddHours(-NetworkMlWindowHours);
        var candidates = await _db.NetworkLogs.AsNoTracking()
            .Where(n => n.TimestampUtc > start && n.TimestampUtc <= end)
            .OrderByDescending(n => n.TimestampUtc)
            .Take(NetworkMlMaxRows)
            .ToListAsync(ct);

        var alerts = new List<IntrusionAlert>();
        foreach (var log in candidates)
        {
            var features = NetworkFeatureExtractor.Build(log);
            var pred     = _networkMl.Predict(features);
            if (pred.Score <= NetworkMlScoreThreshold) continue;

            alerts.Add(new IntrusionAlert(
                AnomalyKind.MLAnomaly, Severity.Medium, log.TargetIp, null,
                $"Network ML anomaly on {log.ScanType} of {log.TargetIp} · score {pred.Score:F2}",
                DateTime.UtcNow));
        }
        return alerts;
    }
}
