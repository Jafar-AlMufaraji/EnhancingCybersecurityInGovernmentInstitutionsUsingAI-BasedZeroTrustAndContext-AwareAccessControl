using AIZTG.Core.Models;

namespace AIZTG.Core.TrustScore;

public sealed class TrustScoreEngine : ITrustScoreEngine
{
    private readonly PolicyWeights _w;

    public TrustScoreEngine(PolicyWeights weights) => _w = weights;

    public PolicyWeights Weights => _w;

    public TrustScoreBreakdown Compute(
        double identity, double device, double location,
        double time, BehaviorBreakdown behavior, double riskPenalty)
    {
        var weighted = _w.Identity * identity
                     + _w.Device   * device
                     + _w.Location * location
                     + _w.Time     * time
                     + _w.Behavior * behavior.Blended;
        var final = Clamp(weighted - riskPenalty);

        return new TrustScoreBreakdown(
            Identity:     identity,
            Device:       device,
            Location:     location,
            Time:         time,
            Behavior:     behavior.Blended,
            RiskPenalty:  riskPenalty,
            Final:        final,
            Reasoning:    BuildReasoning(identity, device, location, time, behavior.Blended, riskPenalty, final),
            BehaviorRule: behavior.RuleScore,
            BehaviorMl:   behavior.MlScore);
    }

    public AccessDecisionKind MapKind(double finalScore)
        => finalScore >= _w.AllowThreshold ? AccessDecisionKind.Allow
         : finalScore >= _w.MfaThreshold   ? AccessDecisionKind.Mfa
         : AccessDecisionKind.Deny;

    private static double Clamp(double v) => v < 0 ? 0 : v > 100 ? 100 : v;

    private static string BuildReasoning(
        double id, double dev, double loc, double time, double beh, double pen, double final)
    {
        var parts = new List<string>();
        if (id  < 50) parts.Add($"low identity ({id:0})");
        if (dev < 40) parts.Add($"untrusted device ({dev:0})");
        if (loc < 40) parts.Add($"unusual location ({loc:0})");
        if (time < 40) parts.Add($"off-hours ({time:0})");
        if (beh < 50) parts.Add($"anomalous behavior ({beh:0})");
        if (pen > 0)  parts.Add($"threat-IP penalty (-{pen:0})");

        return parts.Count == 0
            ? $"all signals nominal → final={final:0.0}"
            : $"reasons: {string.Join(", ", parts)} → final={final:0.0}";
    }
}
