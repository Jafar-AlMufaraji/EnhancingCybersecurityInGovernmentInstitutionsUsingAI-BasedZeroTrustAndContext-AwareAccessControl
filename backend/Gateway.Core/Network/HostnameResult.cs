namespace AIZTG.Core.Network;

public sealed record HostnameResult(
    string                Query,
    bool                  Success,
    string?               Hostname,
    IReadOnlyList<string> Addresses,
    string?               Error);
