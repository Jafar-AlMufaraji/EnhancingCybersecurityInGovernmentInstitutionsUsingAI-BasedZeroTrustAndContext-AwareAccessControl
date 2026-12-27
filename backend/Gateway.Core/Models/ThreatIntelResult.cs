using AIZTG.Data.Entities;

namespace AIZTG.Core.Models;

/// <summary>
/// Output of IThreatIntelPIP. `Level` is null when the IP is not in the threat list.
/// Critical causes PolicyEngine to bypass the formula and deny immediately.
/// </summary>
public sealed record ThreatIntelResult(double Penalty, Severity? Level);
