using System.Net;
using System.Net.Sockets;
using AIZTG.Data.Entities;

namespace AIZTG.Core.Network;

public sealed class HostnameResolver : IHostnameResolver
{
    private readonly NetworkScanLogger _logger;

    public HostnameResolver(NetworkScanLogger logger) => _logger = logger;

    public async Task<HostnameResult> ResolveAsync(string hostOrIp, CancellationToken ct = default)
    {
        if (!HostValidator.IsValid(hostOrIp, out var normalized))
            return new HostnameResult(hostOrIp ?? string.Empty, false, null, Array.Empty<string>(), "Invalid host");
        hostOrIp = normalized;

        HostnameResult result;
        try
        {
            var entry = await Dns.GetHostEntryAsync(hostOrIp, ct);
            result = new HostnameResult(
                hostOrIp,
                true,
                entry.HostName,
                entry.AddressList.Select(a => a.ToString()).ToList(),
                null);
        }
        catch (SocketException ex)
        {
            result = new HostnameResult(hostOrIp, false, null, Array.Empty<string>(), ex.Message);
        }
        catch (ArgumentException ex)
        {
            result = new HostnameResult(hostOrIp, false, null, Array.Empty<string>(), ex.Message);
        }

        await _logger.LogAsync(
            ScanType.Resolve,
            hostOrIp,
            $"{result.Success}; name={result.Hostname ?? "?"}; ips={string.Join(",", result.Addresses)}",
            null,
            ct);

        return result;
    }
}
