using System.Net.NetworkInformation;
using System.Net.Sockets;
using AIZTG.Data.Entities;

namespace AIZTG.Core.Network;

public sealed class PingService : IPingService
{
    private readonly NetworkScanLogger _logger;

    public PingService(NetworkScanLogger logger) => _logger = logger;

    public async Task<PingResult> PingAsync(string host, int timeoutMs = 1000, CancellationToken ct = default)
    {
        if (!HostValidator.IsValid(host, out var normalized))
            return new PingResult(host ?? string.Empty, false, 0, null, "Invalid host");
        host = normalized;

        PingResult result;
        try
        {
            using var ping = new Ping();
            var reply = await ping.SendPingAsync(host, timeoutMs);
            result = new PingResult(
                host,
                Success: reply.Status == IPStatus.Success,
                RoundtripMs: reply.RoundtripTime,
                ResolvedAddress: reply.Address?.ToString(),
                Error: reply.Status == IPStatus.Success ? null : reply.Status.ToString());
        }
        catch (PingException ex)
        {
            result = new PingResult(host, false, 0, null, ex.Message);
        }
        catch (SocketException ex)
        {
            result = new PingResult(host, false, 0, null, ex.Message);
        }

        await _logger.LogAsync(
            ScanType.Ping,
            host,
            $"{result.Success}; rtt={result.RoundtripMs}ms; {result.Error ?? ""}".Trim(';', ' '),
            null,
            ct);

        return result;
    }
}
