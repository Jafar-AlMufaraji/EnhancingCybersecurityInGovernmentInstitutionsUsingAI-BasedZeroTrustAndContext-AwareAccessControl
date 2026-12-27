using System;
using System.Collections.Generic;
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

public sealed partial class PolicyManagerViewModel : ViewModelBase, IAdminPage
{
    private readonly IServiceScopeFactory _scopes;
    private readonly INotificationService _notifications;

    public PolicyManagerViewModel(IServiceScopeFactory scopes, INotificationService notifications)
    {
        _scopes = scopes;
        _notifications = notifications;
    }

    [ObservableProperty] private double _wIdentity = 0.20;
    [ObservableProperty] private double _wDevice   = 0.20;
    [ObservableProperty] private double _wLocation = 0.20;
    [ObservableProperty] private double _wTime     = 0.15;
    [ObservableProperty] private double _wBehavior = 0.25;

    [ObservableProperty] private double _allowThreshold = 80.0;
    [ObservableProperty] private double _mfaThreshold   = 50.0;

    [ObservableProperty] private double _penaltyLow      = 10.0;
    [ObservableProperty] private double _penaltyMedium   = 30.0;
    [ObservableProperty] private double _penaltyHigh     = 50.0;

    [ObservableProperty] private double _mlBlendRules = 0.6;
    [ObservableProperty] private double _mlBlendModel = 0.4;

    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private bool _savedThisSession;

    public double WeightSum => Math.Round(WIdentity + WDevice + WLocation + WTime + WBehavior, 3);
    public bool   WeightSumValid => Math.Abs(WeightSum - 1.0) < 0.01;
    public double MlBlendSum => Math.Round(MlBlendRules + MlBlendModel, 3);
    public bool   MlBlendSumValid => Math.Abs(MlBlendSum - 1.0) < 0.01;

    partial void OnWIdentityChanged(double value)  => RefreshSums();
    partial void OnWDeviceChanged(double value)    => RefreshSums();
    partial void OnWLocationChanged(double value)  => RefreshSums();
    partial void OnWTimeChanged(double value)      => RefreshSums();
    partial void OnWBehaviorChanged(double value)  => RefreshSums();
    partial void OnMlBlendRulesChanged(double value) { RefreshSums(); MlBlendModel = Math.Round(1.0 - value, 2); }

    private void RefreshSums()
    {
        OnPropertyChanged(nameof(WeightSum));
        OnPropertyChanged(nameof(WeightSumValid));
        OnPropertyChanged(nameof(MlBlendSum));
        OnPropertyChanged(nameof(MlBlendSumValid));
    }

    public void OnActivated(string username) { _ = LoadAsync(); }

    [RelayCommand]
    public async Task LoadAsync(CancellationToken ct = default)
    {
        IsBusy = true;
        try
        {
            await using var scope = _scopes.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var rows = await db.PolicyRules.AsNoTracking()
                .ToDictionaryAsync(r => r.Key, r => r.Value, ct);

            WIdentity      = rows.GetValueOrDefault("weight.identity",      0.20);
            WDevice        = rows.GetValueOrDefault("weight.device",        0.20);
            WLocation      = rows.GetValueOrDefault("weight.location",      0.20);
            WTime          = rows.GetValueOrDefault("weight.time",          0.15);
            WBehavior      = rows.GetValueOrDefault("weight.behavior",      0.25);
            AllowThreshold = rows.GetValueOrDefault("threshold.allow",      80.0);
            MfaThreshold   = rows.GetValueOrDefault("threshold.mfa",        50.0);
            PenaltyLow     = rows.GetValueOrDefault("penalty.threat.low",   10.0);
            PenaltyMedium  = rows.GetValueOrDefault("penalty.threat.medium",30.0);
            PenaltyHigh    = rows.GetValueOrDefault("penalty.threat.high",  50.0);
            MlBlendRules   = rows.GetValueOrDefault("ml.blend.rules",       0.6);
            MlBlendModel   = rows.GetValueOrDefault("ml.blend.model",       0.4);
            RefreshSums();
        }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private async Task SaveAsync(CancellationToken ct = default)
    {
        if (!WeightSumValid)
        {
            _notifications.ShowError("Save", $"Trust weights must sum to 1.0 (current {WeightSum:F2})");
            return;
        }
        if (!MlBlendSumValid)
        {
            _notifications.ShowError("Save", $"ML blend must sum to 1.0 (current {MlBlendSum:F2})");
            return;
        }
        if (AllowThreshold <= MfaThreshold)
        {
            _notifications.ShowError("Save", "Allow threshold must exceed MFA threshold");
            return;
        }

        var values = new Dictionary<string, double>
        {
            ["weight.identity"]       = WIdentity,
            ["weight.device"]         = WDevice,
            ["weight.location"]       = WLocation,
            ["weight.time"]           = WTime,
            ["weight.behavior"]       = WBehavior,
            ["threshold.allow"]       = AllowThreshold,
            ["threshold.mfa"]         = MfaThreshold,
            ["penalty.threat.low"]    = PenaltyLow,
            ["penalty.threat.medium"] = PenaltyMedium,
            ["penalty.threat.high"]   = PenaltyHigh,
            ["ml.blend.rules"]        = MlBlendRules,
            ["ml.blend.model"]        = MlBlendModel,
        };

        IsBusy = true;
        try
        {
            await using var scope = _scopes.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            foreach (var (key, value) in values)
            {
                var rule = await db.PolicyRules.FirstOrDefaultAsync(r => r.Key == key, ct);
                if (rule is null)
                {
                    db.PolicyRules.Add(new PolicyRule { Key = key, Value = value, UpdatedAtUtc = DateTime.UtcNow });
                }
                else
                {
                    rule.Value        = value;
                    rule.UpdatedAtUtc = DateTime.UtcNow;
                }
            }

            await db.SaveChangesAsync(ct);
            SavedThisSession = true;
            _notifications.ShowSuccess("Policy saved", "Restart app to apply new weights to TrustScoreEngine");
        }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private async Task ResetDefaultsAsync(CancellationToken ct = default)
    {
        WIdentity = 0.20; WDevice = 0.20; WLocation = 0.20; WTime = 0.15; WBehavior = 0.25;
        AllowThreshold = 80.0; MfaThreshold = 50.0;
        PenaltyLow = 10.0; PenaltyMedium = 30.0; PenaltyHigh = 50.0;
        MlBlendRules = 0.6; MlBlendModel = 0.4;
        RefreshSums();
        _notifications.ShowInfo("Reset", "Defaults loaded — click Save to persist");
        await Task.CompletedTask;
    }
}
