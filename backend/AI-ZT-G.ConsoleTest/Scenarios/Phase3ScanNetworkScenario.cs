using AIZTG.Core.Network;
using AIZTG.Data;
using AIZTG.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace AIZTG.ConsoleTest.Scenarios;

public sealed class Phase3ScanNetworkScenario
{
    private readonly AppDbContext       _db;
    private readonly IPingService       _ping;
    private readonly IPortScanner       _scanner;
    private readonly IHostnameResolver  _resolver;

    public Phase3ScanNetworkScenario(
        AppDbContext db, IPingService ping, IPortScanner scanner, IHostnameResolver resolver)
    {
        _db = db; _ping = ping; _scanner = scanner; _resolver = resolver;
    }

    public async Task<int> RunAsync(CancellationToken ct = default)
    {
        var beforeLogs = await _db.NetworkLogs.CountAsync(ct);

        ScenarioTrace.Net("Ping 127.0.0.1 ...");
        var ping = await _ping.PingAsync("127.0.0.1", 1000, ct);
        ScenarioTrace.Net($"  → success={ping.Success}  rtt={ping.RoundtripMs}ms  addr={ping.ResolvedAddress}");

        ScenarioTrace.Net("Port-scan 127.0.0.1 (22, 80, 443) ...");
        await foreach (var p in _scanner.ScanAsync("127.0.0.1", new[] { 22, 80, 443 }, 1000, ct))
            ScenarioTrace.Net($"  port {p.Port,-5} open={p.Open,-5} {p.ElapsedMs}ms");

        ScenarioTrace.Net("Resolve localhost ...");
        var hn = await _resolver.ResolveAsync("localhost", ct);
        ScenarioTrace.Net($"  → success={hn.Success}  name={hn.Hostname}  ips=[{string.Join(",", hn.Addresses)}]  err={hn.Error}");

        var afterLogs = await _db.NetworkLogs.CountAsync(ct);
        var delta = afterLogs - beforeLogs;

        ScenarioTrace.Assert(ping.Success, "loopback ping succeeded");
        ScenarioTrace.Assert(delta >= 3, $"NetworkLogs rows added (got {delta}, expected ≥3)");

        return ping.Success && delta >= 3 ? 0 : 1;
    }
}
