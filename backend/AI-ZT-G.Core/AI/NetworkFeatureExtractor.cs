using System.Net;
using System.Text.RegularExpressions;
using AIZTG.Data.Entities;

namespace AIZTG.Core.AI;

/// <summary>
/// NetworkLog → NetworkFeatures. Tolerant of two Result formats that coexist in the DB:
/// - Live services: "True; rtt=5ms; …", "open:[22,80] closed:[21,3306]", "True; name=…"
/// - Demo seed: "Reachable · rtt=8 ms", "Open: 22, 80 · Closed: 21, 3306", "hostname → 10.0.0.50"
/// Parse failures default to 0 — never throws.
/// </summary>
public static class NetworkFeatureExtractor
{
    private static readonly Regex OpenBracket   = new(@"open:\[([^\]]*)\]",      RegexOptions.IgnoreCase);
    private static readonly Regex ClosedBracket = new(@"closed:\[([^\]]*)\]",    RegexOptions.IgnoreCase);
    private static readonly Regex OpenPretty    = new(@"Open:\s*([^·\n]+)",      RegexOptions.IgnoreCase);
    private static readonly Regex ClosedPretty  = new(@"Closed:\s*([^·\n]+)",    RegexOptions.IgnoreCase);
    private static readonly Regex DigitToken    = new(@"\b\d+\b");

    public static NetworkFeatures Build(NetworkLog log) => new()
    {
        HourOfDay        = log.TimestampUtc.Hour,
        ScanTypeOrdinal  = (float)(int)log.ScanType,
        TargetFirstOctet = FirstOctet(log.TargetIp),
        ResultLength     = log.Result?.Length ?? 0,
        OpenPortCount    = log.ScanType == ScanType.PortScan ? CountPorts(log.Result, OpenBracket,   OpenPretty)   : 0,
        ClosedPortCount  = log.ScanType == ScanType.PortScan ? CountPorts(log.Result, ClosedBracket, ClosedPretty) : 0,
        IsSuccess        = ParseSuccess(log.Result)
    };

    private static float FirstOctet(string? target)
    {
        if (string.IsNullOrWhiteSpace(target)) return 0;
        return IPAddress.TryParse(target, out var ip) ? ip.GetAddressBytes()[0] : 0;
    }

    private static float CountPorts(string? result, Regex bracket, Regex pretty)
    {
        if (string.IsNullOrEmpty(result)) return 0;

        var m = bracket.Match(result);
        if (!m.Success) m = pretty.Match(result);
        if (!m.Success) return 0;

        var inner = m.Groups[1].Value;
        return string.IsNullOrWhiteSpace(inner) ? 0 : DigitToken.Matches(inner).Count;
    }

    private static float ParseSuccess(string? result)
    {
        if (string.IsNullOrEmpty(result)) return 0;
        if (result.StartsWith("True",      StringComparison.Ordinal))     return 1;
        if (result.StartsWith("False",     StringComparison.Ordinal))     return 0;
        if (result.Contains("Reachable",   StringComparison.OrdinalIgnoreCase)) return 1;
        if (result.Contains("Timeout",     StringComparison.OrdinalIgnoreCase)) return 0;
        if (result.Contains("NXDOMAIN",    StringComparison.OrdinalIgnoreCase)) return 0;
        return 1;
    }
}
