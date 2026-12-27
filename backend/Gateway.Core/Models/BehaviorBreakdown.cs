namespace AIZTG.Core.Models;

/// <summary>
/// Rule-vs-ML split of the Behavior PIP. `MlScore` is <see cref="double.NaN"/> when the anomaly
/// detector is not loaded (rule-only path); `Blended` then equals `RuleScore`.
/// </summary>
public sealed record BehaviorBreakdown(double RuleScore, double MlScore, double Blended);
