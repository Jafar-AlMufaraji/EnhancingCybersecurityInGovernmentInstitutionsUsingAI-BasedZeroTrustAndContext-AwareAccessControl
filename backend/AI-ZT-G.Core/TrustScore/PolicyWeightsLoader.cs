using AIZTG.Data;
using Microsoft.EntityFrameworkCore;

namespace AIZTG.Core.TrustScore;

public sealed class PolicyWeightsLoader
{
    private readonly AppDbContext _db;

    public PolicyWeightsLoader(AppDbContext db) => _db = db;

    public async Task<PolicyWeights> LoadAsync(CancellationToken ct = default)
    {
        var rows = await _db.PolicyRules
            .AsNoTracking()
            .ToDictionaryAsync(r => r.Key, r => r.Value, ct);

        return new PolicyWeights
        {
            Identity            = rows.GetValueOrDefault("weight.identity",      0.20),
            Device              = rows.GetValueOrDefault("weight.device",        0.20),
            Location            = rows.GetValueOrDefault("weight.location",      0.20),
            Time                = rows.GetValueOrDefault("weight.time",          0.15),
            Behavior            = rows.GetValueOrDefault("weight.behavior",      0.25),
            AllowThreshold      = rows.GetValueOrDefault("threshold.allow",      80.0),
            MfaThreshold        = rows.GetValueOrDefault("threshold.mfa",        50.0),
            PenaltyThreatLow    = rows.GetValueOrDefault("penalty.threat.low",   10.0),
            PenaltyThreatMedium = rows.GetValueOrDefault("penalty.threat.medium",30.0),
            PenaltyThreatHigh   = rows.GetValueOrDefault("penalty.threat.high",  50.0),
            MlBlendRules        = rows.GetValueOrDefault("ml.blend.rules",       0.6),
            MlBlendModel        = rows.GetValueOrDefault("ml.blend.model",       0.4)
        };
    }
}
