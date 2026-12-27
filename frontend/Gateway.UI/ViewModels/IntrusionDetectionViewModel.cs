using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AI_ZT_G.UI.Infrastructure;
using AIZTG.Core.Network;
using AIZTG.Data;
using AIZTG.Data.Entities;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AI_ZT_G.UI.ViewModels;

public sealed partial class IntrusionDetectionViewModel : ViewModelBase, IAdminPage
{
    private static readonly AnomalyKind[] IdsKinds =
    {
        AnomalyKind.BruteForce, AnomalyKind.PortScan, AnomalyKind.UnusualTraffic, AnomalyKind.MLAnomaly
    };

    private readonly IServiceScopeFactory _scopes;
    private readonly INotificationService _notifications;

    public IntrusionDetectionViewModel(
        IServiceScopeFactory scopes,
        INotificationService notifications)
    {
        _scopes = scopes;
        _notifications = notifications;
    }

    public ObservableCollection<AnomalyRow> Events { get; } = new();

    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private DateTime? _lastRunUtc;
    [ObservableProperty] private int _bruteForceCount;
    [ObservableProperty] private int _portScanCount;
    [ObservableProperty] private int _unusualTrafficCount;
    [ObservableProperty] private int _mlAnomalyCount;
    [ObservableProperty] private int _totalAlerts;

    public void OnActivated(string username) { _ = LoadEventsAsync(); }

    [RelayCommand]
    private async Task RunNowAsync(CancellationToken ct = default)
    {
        IsBusy = true;
        try
        {
            await using var scope = _scopes.CreateAsyncScope();
            var ids = scope.ServiceProvider.GetRequiredService<IIntrusionDetector>();

            var now = DateTime.UtcNow;
            var alerts = await ids.AnalyzeAsync(now, ct);
            LastRunUtc = now;

            BruteForceCount     = alerts.Count(a => a.Kind == AnomalyKind.BruteForce);
            PortScanCount       = alerts.Count(a => a.Kind == AnomalyKind.PortScan);
            UnusualTrafficCount = alerts.Count(a => a.Kind == AnomalyKind.UnusualTraffic);
            MlAnomalyCount      = alerts.Count(a => a.Kind == AnomalyKind.MLAnomaly);
            TotalAlerts         = alerts.Count;

            _notifications.ShowInfo("IDS run complete",
                $"{TotalAlerts} alerts (BF={BruteForceCount}, PS={PortScanCount}, UT={UnusualTrafficCount}, ML={MlAnomalyCount})");

            await LoadEventsAsync(ct);
        }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    public async Task LoadEventsAsync(CancellationToken ct = default)
    {
        await using var scope = _scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var rows = await db.AnomalyEvents.AsNoTracking()
            .Where(a => IdsKinds.Contains(a.Kind))
            .OrderByDescending(a => a.DetectedAtUtc)
            .Take(200)
            .Select(a => new AnomalyRow(
                a.DetectedAtUtc,
                a.Kind,
                a.Severity,
                a.SourceIp,
                a.Employee != null ? a.Employee.Username : null,
                a.Evidence,
                a.ResolvedAtUtc.HasValue))
            .ToListAsync(ct);

        Events.Clear();
        foreach (var r in rows) Events.Add(r);
    }
}
