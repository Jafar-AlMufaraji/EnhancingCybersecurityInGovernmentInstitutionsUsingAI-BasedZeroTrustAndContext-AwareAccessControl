namespace AIZTG.Core.Network;

public sealed record PortResult(
    string Host,
    int    Port,
    bool   Open,
    long   ElapsedMs);
