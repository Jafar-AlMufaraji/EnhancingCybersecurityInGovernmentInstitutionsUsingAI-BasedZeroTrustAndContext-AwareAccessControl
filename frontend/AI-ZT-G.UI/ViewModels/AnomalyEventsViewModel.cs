using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AI_ZT_G.UI.Infrastructure;
using AIZTG.Data;
using AIZTG.Data.Entities;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OxyPlot;
using OxyPlot.Series;

namespace AI_ZT_G.UI.ViewModels;

public sealed partial class AnomalyEventsViewModel : ViewModelBase, IAdminPage
{
    private readonly IServiceScopeFactory _scopes;

    public AnomalyEventsViewModel(IServiceScopeFactory scopes)
    {
        _scopes = scopes;
        Severities = new ObservableCollection<string> { "All", "Low", "Medium", "High", "Critical" };
        Kinds      = new ObservableCollection<string> { "All", "BruteForce", "PortScan", "UnusualTraffic", "NewDevice", "MLAnomaly", "PolicyDenied" };
        SelectedSeverity = "All";
        SelectedKind     = "All";
    }

    public ObservableCollection<string> Severities { get; }
    public ObservableCollection<string> Kinds { get; }
    public ObservableCollection<AnomalyRow> Rows { get; } = new();

    [ObservableProperty] private string _selectedSeverity = "All";
    [ObservableProperty] private string _selectedKind = "All";
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private PlotModel? _kindDonut;
    [ObservableProperty] private int _totalCount;

    partial void OnSelectedSeverityChanged(string value) { _ = LoadAsync(); }
    partial void OnSelectedKindChanged(string value) { _ = LoadAsync(); }

    public void OnActivated(string username) { _ = LoadAsync(); }

    [RelayCommand]
    public async Task LoadAsync(CancellationToken ct = default)
    {
        IsBusy = true;
        try
        {
            var (rows, byKind) = await QueryAsync(ct);
            Rows.Clear();
            foreach (var r in rows) Rows.Add(r);
            TotalCount = rows.Count;
            KindDonut = BuildDonut(byKind);
        }
        finally { IsBusy = false; }
    }

    private async Task<(List<AnomalyRow> rows, Dictionary<AnomalyKind, int> byKind)> QueryAsync(CancellationToken ct)
    {
        await using var scope = _scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var query = db.AnomalyEvents.AsNoTracking();
        if (SelectedSeverity != "All" && Enum.TryParse<Severity>(SelectedSeverity, out var sev))
            query = query.Where(a => a.Severity == sev);
        if (SelectedKind != "All" && Enum.TryParse<AnomalyKind>(SelectedKind, out var kind))
            query = query.Where(a => a.Kind == kind);

        var rows = await query
            .OrderByDescending(a => a.DetectedAtUtc)
            .Take(500)
            .Select(a => new AnomalyRow(
                a.DetectedAtUtc,
                a.Kind,
                a.Severity,
                a.SourceIp,
                a.Employee != null ? a.Employee.Username : null,
                a.Evidence,
                a.ResolvedAtUtc.HasValue))
            .ToListAsync(ct);

        var byKind = rows.GroupBy(r => r.Kind).ToDictionary(g => g.Key, g => g.Count());
        return (rows, byKind);
    }

    private static PlotModel BuildDonut(Dictionary<AnomalyKind, int> byKind)
    {
        var model = new PlotModel { PlotAreaBorderColor = OxyColors.Transparent };
        var pie = new PieSeries
        {
            StrokeThickness     = 2,
            InnerDiameter       = 0.55,
            AngleSpan           = 360,
            StartAngle          = 0,
            InsideLabelPosition = 0.6,
            TextColor           = OxyColors.White
        };
        foreach (var (k, c) in byKind)
            pie.Slices.Add(new PieSlice(k.ToString(), c) { Fill = ColorFor(k) });
        model.Series.Add(pie);
        return model;
    }

    private static OxyColor ColorFor(AnomalyKind k) => k switch
    {
        AnomalyKind.BruteForce     => OxyColor.Parse("#EF4444"),
        AnomalyKind.PortScan       => OxyColor.Parse("#F59E0B"),
        AnomalyKind.UnusualTraffic => OxyColor.Parse("#A855F7"),
        AnomalyKind.NewDevice      => OxyColor.Parse("#60A5FA"),
        AnomalyKind.MLAnomaly      => OxyColor.Parse("#EC4899"),
        AnomalyKind.PolicyDenied   => OxyColor.Parse("#22C55E"),
        _                          => OxyColor.Parse("#9AA3B2")
    };
}

public sealed record AnomalyRow(
    DateTime DetectedAtUtc,
    AnomalyKind Kind,
    Severity Severity,
    string? SourceIp,
    string? Username,
    string Evidence,
    bool IsResolved);
