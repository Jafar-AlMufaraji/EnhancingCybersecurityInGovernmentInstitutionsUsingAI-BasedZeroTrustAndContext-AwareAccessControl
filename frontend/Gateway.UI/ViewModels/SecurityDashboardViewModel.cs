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
using OxyPlot.Axes;
using OxyPlot.Series;

namespace AI_ZT_G.UI.ViewModels;

public sealed partial class SecurityDashboardViewModel : ViewModelBase, IAdminPage
{
    private readonly IServiceScopeFactory _scopes;

    public SecurityDashboardViewModel(IServiceScopeFactory scopes) => _scopes = scopes;

    [ObservableProperty] private int _totalRequests24h;
    [ObservableProperty] private int _denies24h;
    [ObservableProperty] private int _mfa24h;
    [ObservableProperty] private int _activeAnomalies;
    [ObservableProperty] private double _mfaRatePercent;

    [ObservableProperty] private PlotModel? _timeSeriesPlot;
    [ObservableProperty] private PlotModel? _decisionDonutPlot;

    public ObservableCollection<AccessRequestRow> RecentRequests { get; } = new();

    public void OnActivated(string username) { _ = LoadAsync(); }

    [RelayCommand]
    public async Task LoadAsync(CancellationToken ct = default)
    {
        var (rows, anomalies) = await LoadFromDbAsync(ct);

        var requests24h = rows.Count(r => r.TimestampUtc >= DateTime.UtcNow.AddHours(-24));
        var denies      = rows.Count(r => r.Decision == AccessDecision.Deny);
        var mfa         = rows.Count(r => r.Decision == AccessDecision.Mfa);
        var allowed     = rows.Count(r => r.Decision == AccessDecision.Allow);

        TotalRequests24h = requests24h;
        Denies24h        = denies;
        Mfa24h           = mfa;
        ActiveAnomalies  = anomalies;
        MfaRatePercent   = requests24h == 0 ? 0 : Math.Round(mfa * 100.0 / requests24h, 1);

        RecentRequests.Clear();
        foreach (var row in rows.Take(50)) RecentRequests.Add(row);

        TimeSeriesPlot    = BuildTimeSeries(rows);
        DecisionDonutPlot = BuildDonut(allowed, mfa, denies);
    }

    private async Task<(List<AccessRequestRow> rows, int anomalies)> LoadFromDbAsync(CancellationToken ct)
    {
        await using var scope = _scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var cutoff = DateTime.UtcNow.AddHours(-24);

        var rows = await db.AccessRequests.AsNoTracking()
            .Where(ar => ar.TimestampUtc >= cutoff)
            .OrderByDescending(ar => ar.TimestampUtc)
            .Select(ar => new AccessRequestRow(
                ar.TimestampUtc,
                ar.Employee.Username,
                ar.Decision,
                ar.TrustScore,
                ar.ClientIp))
            .ToListAsync(ct);

        var anomalies = await db.AnomalyEvents.AsNoTracking()
            .CountAsync(a => a.ResolvedAtUtc == null, ct);

        return (rows, anomalies);
    }

    private static PlotModel BuildTimeSeries(List<AccessRequestRow> rows)
    {
        var model = new PlotModel { PlotAreaBorderColor = OxyColors.Transparent };
        model.Axes.Add(new DateTimeAxis
        {
            Position           = AxisPosition.Bottom,
            StringFormat       = "HH:mm",
            IntervalType       = DateTimeIntervalType.Hours,
            MajorGridlineStyle = LineStyle.Dot,
            TextColor          = OxyColor.Parse("#9AA3B2")
        });
        model.Axes.Add(new LinearAxis
        {
            Position           = AxisPosition.Left,
            Minimum            = 0,
            MajorGridlineStyle = LineStyle.Dot,
            TextColor          = OxyColor.Parse("#9AA3B2")
        });

        var buckets = rows
            .GroupBy(r => new DateTime(r.TimestampUtc.Year, r.TimestampUtc.Month, r.TimestampUtc.Day, r.TimestampUtc.Hour, 0, 0, DateTimeKind.Utc))
            .OrderBy(g => g.Key)
            .ToList();

        var series = new LineSeries
        {
            Title           = "Requests/hour",
            Color           = OxyColor.Parse("#60A5FA"),
            StrokeThickness = 2,
            MarkerType      = MarkerType.Circle,
            MarkerSize      = 3,
            MarkerFill      = OxyColor.Parse("#60A5FA"),
            MarkerStroke    = OxyColors.Transparent
        };
        foreach (var b in buckets)
            series.Points.Add(new DataPoint(DateTimeAxis.ToDouble(b.Key), b.Count()));

        model.Series.Add(series);
        return model;
    }

    private static PlotModel BuildDonut(int allow, int mfa, int deny)
    {
        var model = new PlotModel { PlotAreaBorderColor = OxyColors.Transparent };
        var pie = new PieSeries
        {
            StrokeThickness     = 2,
            InsideLabelPosition = 0.5,
            AngleSpan           = 360,
            StartAngle          = 0,
            InnerDiameter       = 0.6,
            TextColor           = OxyColors.White
        };
        if (allow > 0) pie.Slices.Add(new PieSlice("Allow", allow) { Fill = OxyColor.Parse("#22C55E") });
        if (mfa   > 0) pie.Slices.Add(new PieSlice("MFA",   mfa)   { Fill = OxyColor.Parse("#F59E0B") });
        if (deny  > 0) pie.Slices.Add(new PieSlice("Deny",  deny)  { Fill = OxyColor.Parse("#EF4444") });
        model.Series.Add(pie);
        return model;
    }
}

public sealed record AccessRequestRow(
    DateTime TimestampUtc,
    string Username,
    AccessDecision Decision,
    double TrustScore,
    string ClientIp);
