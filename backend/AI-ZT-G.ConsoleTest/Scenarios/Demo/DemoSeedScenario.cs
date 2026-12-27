using AIZTG.Core.Network;
using Microsoft.Extensions.DependencyInjection;

namespace AIZTG.ConsoleTest.Scenarios.Demo;

/// <summary>
/// Orchestrator — runs all Demo seeders in order so every admin page shows
/// populated data before the committee walk-through.
/// Order: access traffic first (real PEP) → then out-of-band anomalies → then network logs →
/// then a final IDS pass so network-ML AnomalyEvents exist without the committee clicking anything.
/// </summary>
public sealed class DemoSeedScenario
{
    private readonly AccessTrafficScenario    _traffic;
    private readonly AnomalyEventSeedScenario _anomalies;
    private readonly NetworkLogSeedScenario   _network;
    private readonly IServiceScopeFactory     _scopes;

    public DemoSeedScenario(
        AccessTrafficScenario traffic,
        AnomalyEventSeedScenario anomalies,
        NetworkLogSeedScenario network,
        IServiceScopeFactory scopes)
    {
        _traffic   = traffic;
        _anomalies = anomalies;
        _network   = network;
        _scopes    = scopes;
    }

    public async Task<int> RunAsync(CancellationToken ct = default)
    {
        Console.WriteLine("================ DEMO SEED — Access Traffic ================");
        var r1 = await _traffic.RunAsync(ct);
        if (r1 != 0) return r1;

        Console.WriteLine("================ DEMO SEED — Anomaly Events ================");
        var r2 = await _anomalies.RunAsync(ct);
        if (r2 != 0) return r2;

        Console.WriteLine("================ DEMO SEED — Network Logs ================");
        var r3 = await _network.RunAsync(ct);
        if (r3 != 0) return r3;

        Console.WriteLine("================ DEMO SEED — IDS Analyze ================");
        // Scoped resolution: IIntrusionDetector depends on Scoped AppDbContext.
        await using var scope = _scopes.CreateAsyncScope();
        var ids = scope.ServiceProvider.GetRequiredService<IIntrusionDetector>();
        var alerts = await ids.AnalyzeAsync(DateTime.UtcNow, ct);
        Console.WriteLine($"[DEMO] IDS AnalyzeAsync → {alerts.Count} alert(s) written to AnomalyEvents");

        Console.WriteLine("================ DEMO SEED — DONE ================");
        return 0;
    }
}
