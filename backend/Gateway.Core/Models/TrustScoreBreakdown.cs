namespace AIZTG.Core.Models;

/// <summary>
/// Per-context scores + final + human-readable reasoning.
/// Returned by ITrustScoreEngine and embedded in PolicyDecision so the UI
/// can render "why" without a second DB roundtrip.
/// <see cref="Behavior"/> is the blended score that feeds the weighted sum;
/// <see cref="BehaviorRule"/> and <see cref="BehaviorMl"/> expose the split so the UI can show both.
/// <see cref="BehaviorMl"/> is NaN when the anomaly detector was not loaded.
/// </summary>
public sealed record TrustScoreBreakdown(
    double Identity,
    double Device,
    double Location,
    double Time,
    double Behavior,
    double RiskPenalty,
    double Final,
    string Reasoning,
    double BehaviorRule,
    double BehaviorMl);
