using System.Net;

namespace AIZTG.Core.Network;

/// <summary>
/// Input-boundary validator for host strings passed to Ping / PortScan / Resolve.
/// Caps length and rejects obviously-malformed inputs (control characters, embedded protocol prefixes,
/// URL-like constructs). Accepts any IPv4/IPv6 literal or DNS-safe hostname.
/// </summary>
internal static class HostValidator
{
    private const int MaxLength = 253;   // RFC 1035 maximum DNS name length

    public static bool IsValid(string host, out string normalized)
    {
        normalized = string.Empty;
        if (string.IsNullOrWhiteSpace(host))    return false;
        host = host.Trim();
        if (host.Length == 0 || host.Length > MaxLength) return false;

        foreach (var c in host)
        {
            if (char.IsControl(c))               return false;
            if (c == ' ' || c == '/' || c == '?' || c == '#' || c == '@' || c == ':' && !IsIpv6Candidate(host))
                return false;
        }

        if (IPAddress.TryParse(host, out _)) { normalized = host; return true; }

        // DNS label check — RFC-simplified.
        foreach (var label in host.Split('.'))
        {
            if (label.Length == 0 || label.Length > 63) return false;
            foreach (var c in label)
                if (!(char.IsLetterOrDigit(c) || c == '-')) return false;
        }
        normalized = host;
        return true;
    }

    private static bool IsIpv6Candidate(string s) => s.Contains(':');
}
