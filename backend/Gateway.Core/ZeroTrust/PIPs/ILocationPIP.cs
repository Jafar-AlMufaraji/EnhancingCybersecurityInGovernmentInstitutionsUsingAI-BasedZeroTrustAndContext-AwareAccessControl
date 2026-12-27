namespace AIZTG.Core.ZeroTrust.PIPs;

/// <summary>
/// Scores the client IP. Simulated: Baghdad office pool = 90, trusted-country dictionary = 70,
/// unknown = 20, -10 if IP looks like VPN (heuristic on simulated range).
/// </summary>
public interface ILocationPIP : IPolicyInformationPoint<string, double> { }
