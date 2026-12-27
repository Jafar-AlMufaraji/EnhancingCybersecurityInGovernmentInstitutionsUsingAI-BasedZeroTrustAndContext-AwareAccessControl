using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AI_ZT_G.UI.Infrastructure;
using AIZTG.Core.AI;
using AIZTG.Data;
using AIZTG.Data.Entities;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OxyPlot;
using OxyPlot.Axes;
using OxyPlot.Series;

namespace AI_ZT_G.UI.ViewModels;

public sealed partial class AiInsightsViewModel : ViewModelBase, IAdminPage
{
    // Evidence emitted by IntrusionDetector.DetectMlAnomaliesAsync starts with this exact prefix.
    // Used to split MLAnomaly events between the login behavior model and the network model.
    private const string NetworkEvidencePrefix = "Network ML anomaly";

    private readonly IServiceScopeFactory _scopes;
    private readonly INotificationService _notifications;
    private readonly IAnomalyDetector _detector;
    private readonly INetworkAnomalyDetector _networkDetector;

    public AiInsightsViewModel(
        IServiceScopeFactory scopes,
        INotificationService notifications,
        IAnomalyDetector detector,
        INetworkAnomalyDetector networkDetector)
    {
        _scopes = scopes;
        _notifications = notifications;
        _detector = detector;
        _networkDetector = networkDetector;
    }

    // Login behavior model ----------------------------------------------------
    [ObservableProperty] private bool _isModelLoaded;
    [ObservableProperty] private string _modelStatusText = "Not loaded";
    [ObservableProperty] private bool _isMetaAvailable;
    [ObservableProperty] private double _auc;
    [ObservableProperty] private DateTime _trainedAtUtc;
    [ObservableProperty] private int _rowsUsed;
    [ObservableProperty] private string _modelSizeText = "—";
    [ObservableProperty] private string _modelPath = string.Empty;

    // Network model -----------------------------------------------------------
    [ObservableProperty] private bool _networkIsLoaded;
    [ObservableProperty] private string _networkStatusText = "Not loaded";
    [ObservableProperty] private bool _networkIsMetaAvailable;
    [ObservableProperty] private double _networkAuc;
    [ObservableProperty] private DateTime _networkTrainedAtUtc;
    [ObservableProperty] private int _networkRowsUsed;
    [ObservableProperty] private string _networkModelSizeText = "—";
    [ObservableProperty] private string _networkModelPath = string.Empty;

    // Timeline / top-5 --------------------------------------------------------
    [ObservableProperty] private PlotModel? _timelinePlot;
    [ObservableProperty] private int _loginMlEvents14d;
    [ObservableProperty] private int _networkMlEvents14d;
    [ObservableProperty] private int _policyDenied14d;

    public ObservableCollection<MlAnomalyRow> TopAnomalies { get; } = new();
    [ObservableProperty] private int _topAnomaliesCount;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RetrainCommand))]
    private bool _isTraining;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RetrainNetworkCommand))]
    private bool _networkIsTraining;

    public void OnActivated(string username) { _ = LoadAsync(); }

    [RelayCommand]
    public async Task LoadAsync(CancellationToken ct = default)
    {
        ModelPath        = App.ResolveModelPath();
        NetworkModelPath = App.ResolveNetworkModelPath();

        LoadModelStatus();
        LoadNetworkModelStatus();
        await Task.WhenAll(
            LoadTimelineAsync(ct),
            LoadTopAnomaliesAsync(ct));
    }

    private void LoadModelStatus()
    {
        IsModelLoaded   = _detector.IsLoaded;
        ModelStatusText = IsModelLoaded ? "Active" : "Not loaded";

        IsMetaAvailable = ModelMetaStore.TryRead(ModelPath, out var meta) && meta is not null;
        if (IsMetaAvailable && meta is not null)
        {
            Auc           = meta.Auc;
            TrainedAtUtc  = meta.TrainedAtUtc;
            RowsUsed      = meta.RowsUsed;
        }

        ModelSizeText = FormatSize(ModelPath);
    }

    private void LoadNetworkModelStatus()
    {
        NetworkIsLoaded   = _networkDetector.IsLoaded;
        NetworkStatusText = NetworkIsLoaded ? "Active" : "Not loaded";

        NetworkIsMetaAvailable = ModelMetaStore.TryRead(NetworkModelPath, out var meta) && meta is not null;
        if (NetworkIsMetaAvailable && meta is not null)
        {
            NetworkAuc          = meta.Auc;
            NetworkTrainedAtUtc = meta.TrainedAtUtc;
            NetworkRowsUsed     = meta.RowsUsed;
        }

        NetworkModelSizeText = FormatSize(NetworkModelPath);
    }

    private async Task LoadTimelineAsync(CancellationToken ct)
    {
        await using var scope = _scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var cutoff = DateTime.UtcNow.Date.AddDays(-13);

        // Split MLAnomaly events by Evidence prefix — the IntrusionDetector writes identical Kind for
        // both models, so the prefix is the only reliable discriminator.
        var mlRaw = await db.AnomalyEvents.AsNoTracking()
            .Where(a => a.Kind == AnomalyKind.MLAnomaly && a.DetectedAtUtc >= cutoff)
            .Select(a => new { a.DetectedAtUtc, a.Evidence })
            .ToListAsync(ct);

        var loginMl   = mlRaw.Where(r => !r.Evidence.StartsWith(NetworkEvidencePrefix))
                              .Select(r => r.DetectedAtUtc.Date).ToList();
        var networkMl = mlRaw.Where(r =>  r.Evidence.StartsWith(NetworkEvidencePrefix))
                              .Select(r => r.DetectedAtUtc.Date).ToList();

        var denied = await db.AnomalyEvents.AsNoTracking()
            .Where(a => a.Kind == AnomalyKind.PolicyDenied
                     && a.DetectedAtUtc >= cutoff
                     && a.Evidence.Contains("anomalous behavior"))
            .Select(a => a.DetectedAtUtc.Date)
            .ToListAsync(ct);

        LoginMlEvents14d   = loginMl.Count;
        NetworkMlEvents14d = networkMl.Count;
        PolicyDenied14d    = denied.Count;

        TimelinePlot = BuildTimeline(cutoff, loginMl, networkMl, denied);
    }

    private async Task LoadTopAnomaliesAsync(CancellationToken ct)
    {
        await using var scope = _scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var cutoff = DateTime.UtcNow.AddDays(-7);

        var rows = await db.AccessRequests.AsNoTracking()
            .Where(ar => ar.TrustScoreRecord != null
                      && ar.TrustScoreRecord.BehaviorMlScore != null
                      && ar.TrustScoreRecord.BehaviorMlScore < 50
                      && ar.TimestampUtc >= cutoff)
            .OrderBy(ar => ar.TrustScoreRecord!.BehaviorMlScore)
            .Take(5)
            .Select(ar => new MlAnomalyRow(
                ar.TimestampUtc,
                ar.Employee.Username,
                ar.TrustScoreRecord!.BehaviorMlScore ?? 0,
                ar.TrustScoreRecord.BehaviorScore,
                ar.TrustScore,
                ar.Decision))
            .ToListAsync(ct);

        TopAnomalies.Clear();
        foreach (var r in rows) TopAnomalies.Add(r);
        TopAnomaliesCount = rows.Count;
    }

    private bool CanRetrain() => !IsTraining;

    [RelayCommand(CanExecute = nameof(CanRetrain))]
    private async Task RetrainAsync(CancellationToken ct = default)
    {
        IsTraining = true;
        try
        {
            var report = await _detector.TrainAsync(ModelPath, ct);
            var meta = new ModelMeta(report.AreaUnderRocCurve, DateTime.UtcNow, report.TrainingRows + report.EvalRows);
            ModelMetaStore.Write(ModelPath, meta);

            LoadModelStatus();
            _notifications.ShowSuccess("Login model retrained", $"AUC {report.AreaUnderRocCurve:F2} ({report.TrainingRows + report.EvalRows} rows)");
        }
        catch (Exception ex)
        {
            _notifications.ShowError("Retrain failed", ex.Message);
        }
        finally { IsTraining = false; }
    }

    private bool CanRetrainNetwork() => !NetworkIsTraining;

    [RelayCommand(CanExecute = nameof(CanRetrainNetwork))]
    private async Task RetrainNetworkAsync(CancellationToken ct = default)
    {
        NetworkIsTraining = true;
        try
        {
            var report = await _networkDetector.TrainAsync(NetworkModelPath, ct);
            var meta = new ModelMeta(report.AreaUnderRocCurve, DateTime.UtcNow, report.TrainingRows);
            ModelMetaStore.Write(NetworkModelPath, meta);

            LoadNetworkModelStatus();
            _notifications.ShowSuccess("Network model retrained", $"AUC {report.AreaUnderRocCurve:F2} ({report.TrainingRows} rows)");
        }
        catch (InvalidOperationException ex)
        {
            _notifications.ShowWarning("Retrain skipped", ex.Message);
        }
        catch (Exception ex)
        {
            _notifications.ShowError("Retrain failed", ex.Message);
        }
        finally { NetworkIsTraining = false; }
    }

    private static string FormatSize(string path)
    {
        if (!File.Exists(path)) return "—";
        var len = new FileInfo(path).Length;
        return len < 1024 ? $"{len} B"
             : len < 1024 * 1024 ? $"{len / 1024.0:F1} KB"
             : $"{len / (1024.0 * 1024.0):F2} MB";
    }

    private static PlotModel BuildTimeline(DateTime cutoff, List<DateTime> loginMl, List<DateTime> networkMl, List<DateTime> denied)
    {
        var model = new PlotModel { PlotAreaBorderColor = OxyColors.Transparent };
        model.Axes.Add(new DateTimeAxis
        {
            Position           = AxisPosition.Bottom,
            StringFormat       = "MM/dd",
            IntervalType       = DateTimeIntervalType.Days,
            MajorGridlineStyle = LineStyle.Dot,
            TextColor          = OxyColor.Parse("#9AA3B2"),
            Minimum            = DateTimeAxis.ToDouble(cutoff),
            Maximum            = DateTimeAxis.ToDouble(DateTime.UtcNow.Date.AddDays(1))
        });
        model.Axes.Add(new LinearAxis
        {
            Position           = AxisPosition.Left,
            Minimum            = 0,
            MajorGridlineStyle = LineStyle.Dot,
            TextColor          = OxyColor.Parse("#9AA3B2")
        });

        model.Series.Add(MakeSeries("Login ML",               loginMl,   OxyColor.Parse("#EC4899"), cutoff));
        model.Series.Add(MakeSeries("Network ML",             networkMl, OxyColor.Parse("#F59E0B"), cutoff));
        model.Series.Add(MakeSeries("Policy denied (behavior)", denied,  OxyColor.Parse("#22C55E"), cutoff));
        return model;
    }

    private static LineSeries MakeSeries(string title, List<DateTime> dates, OxyColor color, DateTime cutoff)
    {
        var grouped = dates.GroupBy(d => d).ToDictionary(g => g.Key, g => g.Count());
        var series = new LineSeries
        {
            Title           = title,
            Color           = color,
            StrokeThickness = 2,
            MarkerType      = MarkerType.Circle,
            MarkerSize      = 3,
            MarkerFill      = color,
            MarkerStroke    = OxyColors.Transparent
        };
        for (var day = cutoff; day <= DateTime.UtcNow.Date; day = day.AddDays(1))
        {
            grouped.TryGetValue(day, out var count);
            series.Points.Add(new DataPoint(DateTimeAxis.ToDouble(day), count));
        }
        return series;
    }
}

public sealed record MlAnomalyRow(
    DateTime TimestampUtc,
    string Username,
    double MlScore,
    double BehaviorBlended,
    double FinalTrust,
    AccessDecision Decision);
