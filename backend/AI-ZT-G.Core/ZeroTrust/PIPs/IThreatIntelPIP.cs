using AIZTG.Core.Models;

namespace AIZTG.Core.ZeroTrust.PIPs;

/// <summary>
/// Looks up an IP in ThreatIps. Returns (penalty, level).
/// Critical returns (0, Critical) — the penalty is irrelevant because PolicyEngine
/// short-circuits to Deny on Critical. Low/Med/High return their CVSS-midpoint penalty.
/// </summary>
public interface IThreatIntelPIP : IPolicyInformationPoint<string, ThreatIntelResult> { }
