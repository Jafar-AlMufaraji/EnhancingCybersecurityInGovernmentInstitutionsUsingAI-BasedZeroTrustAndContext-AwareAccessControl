using System;
using System.Collections.Generic;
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

public sealed partial class IpScannerViewModel : ViewModelBase, IAdminPage
{
    private static readonly int[] CommonPorts = { 22, 53, 80, 135, 139, 443, 445, 3306, 3389, 5432, 5900, 8080, 8443 };

    private readonly IServiceScopeFactory _scopes;
    private readonly INotificationService _notifications;
    private readonly INetworkAnomalyDetector _networkMl;

    public IpScannerViewModel(
        IServiceScopeFactory scopes,
        INotificationService notifications,
        INetworkAnomalyDetector networkMl)
    {
        _scopes = scopes;
        _notifications = notifications;
        _networkMl = networkMl;
    }

    public ObservableCollection<PortResult> OpenPorts { get; } = new();

    [ObservableProperty] private string _query = "127.0.0.1";
    [ObservableProperty] private bool _isBusy;

    [ObservableProperty] private string? _hostnameInfo;
    [ObservableProperty] private string? _addressList;
    [ObservableProperty] private string? _pingInfo;
    [ObservableProperty] private bool _pingSuccess;
    [ObservableProperty] private string? _threatInfo;
    [ObservableProperty] private bool _isThreat;
    [ObservableProperty] private int _portsScanned;
    [ObservableProperty] private int _portsOpen;

    // AI Assessment (5th card) — 4 IsVisible flags drive colour-coded verdict text without a converter.
    [ObservableProperty] private bool _aiAssessmentVisible;
    [ObservableProperty] private bool _aiModelActive;
    [ObservableProperty] private double? _aiScore;
    [ObservableProperty] private string _aiVerdict = string.Empty;
    [ObservableProperty] private string _aiReasoning = string.Empty;
    [ObservableProperty] private bool _aiVerdictBenign;
    [ObservableProperty] private bool _aiVerdictSuspicious;
    [ObservableProperty] private bool _aiVerdictAnomalous;
    [ObservableProperty] private bool _aiVerdictUnknown;

    public string AiReasoningLine => AiScore is null
        ? AiReasoning
        : $"{AiReasoning} · score {AiScore.Value:F3}";

    partial void OnAiReasoningChanged(string value) => OnPropertyChanged(nameof(AiReasoningLine));
    partial void OnAiScoreChanged(double? value)    => OnPropertyChanged(nameof(AiReasoningLine));

    public void OnActivated(string username) { }

    [RelayCommand]
    private async Task ScanAsync(CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(Query))
        {
            _notifications.ShowError("Scan", "Enter a host or IP");
            return;
        }

        IsBusy = true;
        ResetResults();
        try
        {
            await using var scope = _scopes.CreateAsyncScope();
            var sp       = scope.ServiceProvider;
            var resolver = sp.GetRequiredService<IHostnameResolver>();
            var pinger   = sp.GetRequiredService<IPingService>();
            var scanner  = sp.GetRequiredService<IPortScanner>();
            var db       = sp.GetRequiredService<AppDbContext>();

            var resolved = await resolver.ResolveAsync(Query, ct);
            HostnameInfo = resolved.Success
                ? $"✓ {resolved.Query} → {resolved.Hostname ?? "(no PTR)"}"
                : $"✗ {resolved.Query} — {resolved.Error}";
            AddressList = resolved.Success && resolved.Addresses.Count > 0
                ? string.Join(", ", resolved.Addresses)
                : null;

            var pingTarget = resolved.Addresses.FirstOrDefault() ?? Query;
            var pingResult = await pinger.PingAsync(pingTarget, 1000, ct);
            PingSuccess = pingResult.Success;
            PingInfo = pingResult.Success
                ? $"{pingResult.Host} ({pingResult.ResolvedAddress}) — {pingResult.RoundtripMs} ms"
                : $"{pingResult.Host} — {pingResult.Error ?? "no reply"}";

            PortsScanned = CommonPorts.Length;
            var closed = new List<int>();
            await foreach (var r in scanner.ScanAsync(pingTarget, CommonPorts, 1000, ct))
            {
                if (r.Open) { OpenPorts.Add(r); PortsOpen++; }
                else closed.Add(r.Port);
            }

            var threats = resolved.Addresses.Concat(new[] { Query, pingTarget }).Distinct().ToArray();
            var threat = await db.ThreatIps.AsNoTracking()
                .FirstOrDefaultAsync(t => threats.Contains(t.IpAddress), ct);
            IsThreat = threat is not null;
            ThreatInfo = threat is null
                ? "No match in threat intelligence database"
                : $"⚠ {threat.IpAddress} — {threat.Severity} (source: {threat.Source})";

            RunAiAssessment(pingTarget, closed);

            _notifications.ShowInfo("Scan complete",
                $"{Query}: {PortsOpen}/{PortsScanned} open, threat={IsThreat}, ai={AiVerdict}");
        }
        finally { IsBusy = false; }
    }

    private void RunAiAssessment(string target, List<int> closedPorts)
    {
        AiModelActive = _networkMl.IsLoaded;
        AiAssessmentVisible = true;

        if (!_networkMl.IsLoaded)
        {
            AiScore = null;
            AiVerdict = "Model not loaded";
            AiReasoning = "network-model.zip missing — run train-network-ml to enable AI assessment";
            SetVerdictFlags(unknown: true);
            return;
        }

        var openCsv   = string.Join(", ", OpenPorts.Select(p => p.Port));
        var closedCsv = string.Join(", ", closedPorts);
        var log = new NetworkLog
        {
            ScanType     = ScanType.PortScan,
            TargetIp     = target,
            Result       = $"Open: {openCsv} · Closed: {closedCsv}",
            TimestampUtc = DateTime.UtcNow
        };

        var features = NetworkFeatureExtractor.Build(log);
        var pred     = _networkMl.Predict(features);
        AiScore = pred.Score;

        if (pred.Score <= 0.40)
        {
            AiVerdict = "Benign";
            SetVerdictFlags(benign: true);
        }
        else if (pred.Score <= 0.60)
        {
            AiVerdict = "Suspicious";
            SetVerdictFlags(suspicious: true);
        }
        else
        {
            AiVerdict = "Anomalous";
            SetVerdictFlags(anomalous: true);
        }

        AiReasoning = BuildReasoning(features);
        if (IsThreat) AiReasoning += " · IP in ThreatIps registry";
    }

    private static string BuildReasoning(NetworkFeatures f)
    {
        var external = f.TargetFirstOctet >= 128 && f.TargetFirstOctet != 192 && f.TargetFirstOctet != 172 && f.TargetFirstOctet != 10;
        return (f.OpenPortCount, external) switch
        {
            ( > 5,  true)  => "Unusual port profile + external IP class",
            ( > 5,  false) => "Unusual open-port count on internal host",
            ( > 0,  true)  => "External scan with some services exposed",
            ( > 0,  false) => "Clean internal scan pattern",
            (_,     true)  => "External host, no services reachable",
            _              => "Internal host, no services reachable"
        };
    }

    private void SetVerdictFlags(bool benign = false, bool suspicious = false, bool anomalous = false, bool unknown = false)
    {
        AiVerdictBenign     = benign;
        AiVerdictSuspicious = suspicious;
        AiVerdictAnomalous  = anomalous;
        AiVerdictUnknown    = unknown;
    }

    private void ResetResults()
    {
        HostnameInfo = null;
        AddressList = null;
        PingInfo = null;
        PingSuccess = false;
        ThreatInfo = null;
        IsThreat = false;
        PortsScanned = 0;
        PortsOpen = 0;
        OpenPorts.Clear();

        AiAssessmentVisible = false;
        AiModelActive = false;
        AiScore = null;
        AiVerdict = string.Empty;
        AiReasoning = string.Empty;
        SetVerdictFlags();
    }
}
