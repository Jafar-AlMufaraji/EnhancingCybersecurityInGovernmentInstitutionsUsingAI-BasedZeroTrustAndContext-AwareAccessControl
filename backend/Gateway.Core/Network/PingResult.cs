namespace AIZTG.Core.Network;

public sealed record PingResult(
    string  Host,
    bool    Success,
    long    RoundtripMs,
    string? ResolvedAddress,
    string? Error);
