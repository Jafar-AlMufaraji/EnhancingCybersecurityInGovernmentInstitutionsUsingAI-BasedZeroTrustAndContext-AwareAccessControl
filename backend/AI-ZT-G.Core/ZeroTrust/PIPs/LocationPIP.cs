namespace AIZTG.Core.ZeroTrust.PIPs;

/// <summary>
/// SIMULATED for PoC — production uses MaxMind GeoIP2 (or equivalent) for IP → country/ASN lookup.
/// Rationale: ADR forbids external services / subscriptions. Replacement path: swap the static
/// prefix arrays for a MaxMind DB reader behind the same ILocationPIP contract.
/// </summary>
public sealed class LocationPIP : ILocationPIP
{
    private static readonly string[] OfficePoolPrefixes = { "10.", "192.168.", "172.", "127." };
    private static readonly string[] TrustedCountryPrefixes = { "203.0.113.", "5.32.", "5.62." };
    private static readonly string[] VpnPrefixes = { "198.51.100." };

    public Task<double> EvaluateAsync(string input, CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(input))
            return Task.FromResult(20d);

        var score = OfficePoolPrefixes.Any(p => input.StartsWith(p))
            ? 90d
            : TrustedCountryPrefixes.Any(p => input.StartsWith(p))
                ? 70d
                : 20d;

        if (VpnPrefixes.Any(p => input.StartsWith(p)))
            score -= 10;

        return Task.FromResult(Math.Clamp(score, 0, 100));
    }
}
