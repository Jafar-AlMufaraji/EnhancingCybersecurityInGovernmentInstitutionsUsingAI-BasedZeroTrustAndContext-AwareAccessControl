using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AI_ZT_G.UI.Infrastructure;
using AIZTG.Core.AI;
using AIZTG.Core.Network;
using AIZTG.Data;
using AIZTG.Data.Entities;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AI_ZT_G.UI.ViewModels;

public sealed partial class NetworkMonitorViewModel : ViewModelBase, IAdminPage
{
    private readonly IServiceScopeFactory _scopes;
    private readonly INotificationService _notifications;
    private readonly INetworkAnomalyDetector _networkAi;

    public NetworkMonitorViewModel(
        IServiceScopeFactory scopes,
        INotificationService notifications,
        INetworkAnomalyDetector networkAi)
    {
        _scopes = scopes;
        _notifications = notifications;
        _networkAi = networkAi;
    }

    [ObservableProperty] private bool _isNetworkAiActive;
    [ObservableProperty] private string _networkAucText = string.Empty;
    [ObservableProperty] private bool _hasNetworkAuc;

    public ObservableCollection<PortResult> ScanResults { get; } = new();
    public ObservableCollection<NetworkLogRow> RecentLogs { get; } = new();

    [ObservableProperty] private string _pingHost = "127.0.0.1";
    [ObservableProperty] private string? _pingResult;
    [ObservableProperty] private bool _pingIsBusy;

    [ObservableProperty] private string _scanHost = "127.0.0.1";
    [ObservableProperty] private string _scanPorts = "22,80,443,3306,5432,5900,8080";
    [ObservableProperty] private bool _scanIsBusy;
    [ObservableProperty] private int _scanOpenCount;

    public void OnActivated(string username)
    {
        LoadNetworkAiStatus();
        _ = LoadLogsAsync();
    }

    private void LoadNetworkAiStatus()
    {
        IsNetworkAiActive = _networkAi.IsLoaded;
        var modelPath = App.ResolveNetworkModelPath();
        if (ModelMetaStore.TryRead(modelPath, out var meta) && meta is not null)
        {
            NetworkAucText = $"AUC {meta.Auc:F2}";
            HasNetworkAuc  = true;
        }
        else
        {
            NetworkAucText = string.Empty;
            HasNetworkAuc  = false;
        }
    }

    [RelayCommand]
    private void OpenAiInsights()
    {
        AdminShellViewModel.Current?.NavigateTo<AiInsightsViewModel>();
    }

    [RelayCommand]
    private async Task PingAsync(CancellationToken ct = default)
    {
        PingIsBusy = true;
        PingResult = null;
        try
        {
            await using var scope = _scopes.CreateAsyncScope();
            var ping = scope.ServiceProvider.GetRequiredService<IPingService>();
            var result = await ping.PingAsync(PingHost, 1000, ct);
            PingResult = result.Success
                ? $"✓ {result.Host} ({result.ResolvedAddress}) — {result.RoundtripMs} ms"
                : $"✗ {result.Host} — {result.Error ?? "no reply"}";
            if (result.Success) _notifications.ShowSuccess("Ping", $"{result.Host} replied in {result.RoundtripMs} ms");
            else _notifications.ShowWarning("Ping failed", result.Error ?? "no reply");
        }
        finally
        {
            PingIsBusy = false;
            await LoadLogsAsync(ct);
        }
    }

    [RelayCommand]
    private async Task ScanAsync(CancellationToken ct = default)
    {
        ScanIsBusy = true;
        ScanResults.Clear();
        ScanOpenCount = 0;
        try
        {
            var ports = ScanPorts.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(p => int.TryParse(p, out var n) ? n : 0)
                .Where(n => n is > 0 and < 65536)
                .ToArray();

            if (ports.Length == 0)
            {
                _notifications.ShowError("Scan", "No valid ports provided");
                return;
            }

            await using var scope = _scopes.CreateAsyncScope();
            var scanner = scope.ServiceProvider.GetRequiredService<IPortScanner>();
            await foreach (var r in scanner.ScanAsync(ScanHost, ports, 1000, ct))
            {
                ScanResults.Add(r);
                if (r.Open) ScanOpenCount++;
            }
            _notifications.ShowInfo("Scan complete", $"{ScanHost}: {ScanOpenCount}/{ports.Length} open");
        }
        finally
        {
            ScanIsBusy = false;
            await LoadLogsAsync(ct);
        }
    }

    [RelayCommand]
    public async Task LoadLogsAsync(CancellationToken ct = default)
    {
        await using var scope = _scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var rows = await db.NetworkLogs.AsNoTracking()
            .OrderByDescending(n => n.TimestampUtc)
            .Take(50)
            .Select(n => new NetworkLogRow(n.TimestampUtc, n.ScanType, n.TargetIp, n.Result))
            .ToListAsync(ct);
        RecentLogs.Clear();
        foreach (var r in rows) RecentLogs.Add(r);
    }
}

public sealed record NetworkLogRow(
    DateTime TimestampUtc,
    ScanType ScanType,
    string TargetIp,
    string Result);
