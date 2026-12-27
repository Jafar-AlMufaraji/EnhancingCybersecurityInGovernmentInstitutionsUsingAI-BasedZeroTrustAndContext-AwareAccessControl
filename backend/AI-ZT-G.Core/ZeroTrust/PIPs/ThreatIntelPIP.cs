using AIZTG.Core.Models;
using AIZTG.Core.TrustScore;
using AIZTG.Data;
using AIZTG.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace AIZTG.Core.ZeroTrust.PIPs;

/// <summary>
/// SIMULATED for PoC — threat data source is a locally-seeded `ThreatIps` table (20 RFC-5737
/// addresses) instead of a live feed (AbuseIPDB, AlienVault OTX, Microsoft Threat Intelligence).
/// Rationale: ADR forbids external services / subscriptions.
/// Replacement path: swap the `_db.ThreatIps` query for a cached client over the external feed's
/// REST API — this class stays unchanged; only the data source moves.
/// </summary>
public sealed class ThreatIntelPIP : IThreatIntelPIP
{
    private readonly AppDbContext _db;
    private readonly PolicyWeights _weights;

    public ThreatIntelPIP(AppDbContext db, PolicyWeights weights)
    {
        _db = db;
        _weights = weights;
    }

    public async Task<ThreatIntelResult> EvaluateAsync(string input, CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(input))
            return new ThreatIntelResult(0, null);

        var severity = await _db.ThreatIps.AsNoTracking()
            .Where(t => t.IpAddress == input)
            .Select(t => (Severity?)t.Severity)
            .FirstOrDefaultAsync(ct);

        return severity switch
        {
            Severity.Low      => new ThreatIntelResult(_weights.PenaltyThreatLow, Severity.Low),
            Severity.Medium   => new ThreatIntelResult(_weights.PenaltyThreatMedium, Severity.Medium),
            Severity.High     => new ThreatIntelResult(_weights.PenaltyThreatHigh, Severity.High),
            Severity.Critical => new ThreatIntelResult(0, Severity.Critical),
            _                 => new ThreatIntelResult(0, null)
        };
    }
}
