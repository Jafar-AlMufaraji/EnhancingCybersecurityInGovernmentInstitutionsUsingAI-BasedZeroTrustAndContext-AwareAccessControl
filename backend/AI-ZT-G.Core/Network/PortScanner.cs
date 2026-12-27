using System.Diagnostics;
using System.Net.Sockets;
using System.Runtime.CompilerServices;
using AIZTG.Data.Entities;

namespace AIZTG.Core.Network;

public sealed class PortScanner : IPortScanner
{
    private readonly NetworkScanLogger _logger;

    public PortScanner(NetworkScanLogger logger) => _logger = logger;

    public async IAsyncEnumerable<PortResult> ScanAsync(
        string host,
        IEnumerable<int> ports,
        int timeoutMs = 1000,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        if (!HostValidator.IsValid(host, out var normalized))
            yield break;
        host = normalized;

        var collected = new List<PortResult>();
        foreach (var port in ports)
        {
            var result = await ScanOneAsync(host, port, timeoutMs, ct);
            collected.Add(result);
            yield return result;
        }

        var openCsv   = string.Join(",", collected.Where(r => r.Open).Select(r => r.Port));
        var closedCsv = string.Join(",", collected.Where(r => !r.Open).Select(r => r.Port));
        await _logger.LogAsync(ScanType.PortScan, host, $"open:[{openCsv}] closed:[{closedCsv}]", null, ct);
    }

    private static async Task<PortResult> ScanOneAsync(string host, int port, int timeoutMs, CancellationToken ct)
    {
        using var client = new TcpClient();
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeoutCts.CancelAfter(timeoutMs);
        var sw = Stopwatch.StartNew();
        bool open;
        try
        {
            await client.ConnectAsync(host, port, timeoutCts.Token);
            open = true;
        }
        catch (OperationCanceledException) { open = false; }
        catch (SocketException)             { open = false; }
        sw.Stop();
        return new PortResult(host, port, open, sw.ElapsedMilliseconds);
    }
}
