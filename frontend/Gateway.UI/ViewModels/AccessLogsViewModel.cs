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

namespace AI_ZT_G.UI.ViewModels;

public sealed partial class AccessLogsViewModel : ViewModelBase, IAdminPage
{
    private readonly IServiceScopeFactory _scopes;

    public AccessLogsViewModel(IServiceScopeFactory scopes)
    {
        _scopes = scopes;
        Filters = new ObservableCollection<string> { "All", "Allow", "Mfa", "Deny" };
        SelectedFilter = "All";
    }

    public ObservableCollection<string> Filters { get; }
    public ObservableCollection<AccessLogRow> Rows { get; } = new();

    [ObservableProperty] private string _selectedFilter = "All";
    [ObservableProperty] private int _currentPage = 1;
    [ObservableProperty] private int _pageSize = 50;
    [ObservableProperty] private int _totalCount;
    [ObservableProperty] private bool _isBusy;

    public int TotalPages => TotalCount == 0 ? 1 : (int)Math.Ceiling(TotalCount / (double)PageSize);

    partial void OnSelectedFilterChanged(string value)
    {
        CurrentPage = 1;
        _ = LoadAsync();
    }

    partial void OnTotalCountChanged(int value) => OnPropertyChanged(nameof(TotalPages));

    public void OnActivated(string username) { _ = LoadAsync(); }

    [RelayCommand]
    public async Task LoadAsync(CancellationToken ct = default)
    {
        IsBusy = true;
        try
        {
            var (total, rows) = await QueryAsync(ct);
            TotalCount = total;
            Rows.Clear();
            foreach (var r in rows) Rows.Add(r);
        }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private async Task NextPageAsync()
    {
        if (CurrentPage >= TotalPages) return;
        CurrentPage++;
        await LoadAsync();
    }

    [RelayCommand]
    private async Task PrevPageAsync()
    {
        if (CurrentPage <= 1) return;
        CurrentPage--;
        await LoadAsync();
    }

    private async Task<(int total, List<AccessLogRow> rows)> QueryAsync(CancellationToken ct)
    {
        await using var scope = _scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var query = db.AccessRequests.AsNoTracking();
        if (SelectedFilter != "All" && Enum.TryParse<AccessDecision>(SelectedFilter, out var decision))
            query = query.Where(ar => ar.Decision == decision);

        var total = await query.CountAsync(ct);
        var rows = await query
            .OrderByDescending(ar => ar.TimestampUtc)
            .Skip((CurrentPage - 1) * PageSize)
            .Take(PageSize)
            .Select(ar => new AccessLogRow(
                ar.TimestampUtc,
                ar.Employee.Username,
                ar.Decision,
                ar.TrustScore,
                ar.ClientIp,
                ar.Reasoning,
                ar.TrustScoreRecord != null ? ar.TrustScoreRecord.IdentityScore : (double?)null,
                ar.TrustScoreRecord != null ? ar.TrustScoreRecord.DeviceScore   : (double?)null,
                ar.TrustScoreRecord != null ? ar.TrustScoreRecord.LocationScore : (double?)null,
                ar.TrustScoreRecord != null ? ar.TrustScoreRecord.TimeScore     : (double?)null,
                ar.TrustScoreRecord != null ? ar.TrustScoreRecord.BehaviorScore : (double?)null,
                ar.TrustScoreRecord != null ? ar.TrustScoreRecord.BehaviorRuleScore : null,
                ar.TrustScoreRecord != null ? ar.TrustScoreRecord.BehaviorMlScore   : null,
                ar.TrustScoreRecord != null ? ar.TrustScoreRecord.RiskPenalty   : (double?)null))
            .ToListAsync(ct);

        return (total, rows);
    }
}

public sealed record AccessLogRow(
    DateTime TimestampUtc,
    string Username,
    AccessDecision Decision,
    double TrustScore,
    string ClientIp,
    string Reasoning,
    double? Identity,
    double? Device,
    double? Location,
    double? Time,
    double? BehaviorBlended,
    double? BehaviorRule,
    double? BehaviorMl,
    double? RiskPenalty)
{
    public bool HasBreakdown => Identity.HasValue;
    public string IdentityText        => Identity.HasValue        ? Identity.Value.ToString("F0")        : "—";
    public string DeviceText          => Device.HasValue          ? Device.Value.ToString("F0")          : "—";
    public string LocationText        => Location.HasValue        ? Location.Value.ToString("F0")        : "—";
    public string TimeText            => Time.HasValue            ? Time.Value.ToString("F0")            : "—";
    public string BehaviorBlendedText => BehaviorBlended.HasValue ? BehaviorBlended.Value.ToString("F0") : "—";
    public string BehaviorRuleText    => BehaviorRule.HasValue    ? BehaviorRule.Value.ToString("F0")    : "—";
    public string BehaviorMlText      => BehaviorMl.HasValue      ? BehaviorMl.Value.ToString("F0")      : "—";
    public string RiskPenaltyText     => RiskPenalty.HasValue     ? RiskPenalty.Value.ToString("F0")     : "—";
}
