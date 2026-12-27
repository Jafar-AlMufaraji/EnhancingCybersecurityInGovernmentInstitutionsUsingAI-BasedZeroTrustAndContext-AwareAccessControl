using AI_ZT_G.UI.Infrastructure;
using AIZTG.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;

namespace AI_ZT_G.UI.ViewModels;

public sealed partial class EmployeeHomeViewModel : ViewModelBase
{
    private readonly INavigationService _nav;

    private SessionToken? _session;

    public EmployeeHomeViewModel(INavigationService nav) => _nav = nav;

    [ObservableProperty] private string _username = string.Empty;
    [ObservableProperty] private string _sessionIdShort = string.Empty;
    [ObservableProperty] private double _trustScore;
    [ObservableProperty] private double _identityScore;
    [ObservableProperty] private double _deviceScore;
    [ObservableProperty] private double _locationScore;
    [ObservableProperty] private double _timeScore;
    [ObservableProperty] private double _behaviorScore;
    [ObservableProperty] private double _riskPenalty;

    public void Initialize(SessionToken session, string username, PolicyDecision decision)
    {
        _session        = session;
        Username        = username;
        SessionIdShort  = session.SessionId.ToString("N")[..8] + "...";
        TrustScore      = decision.Breakdown.Final;
        IdentityScore   = decision.Breakdown.Identity;
        DeviceScore     = decision.Breakdown.Device;
        LocationScore   = decision.Breakdown.Location;
        TimeScore       = decision.Breakdown.Time;
        BehaviorScore   = decision.Breakdown.Behavior;
        RiskPenalty     = decision.Breakdown.RiskPenalty;
    }

    [RelayCommand]
    private void OpenDocuments()
    {
        if (_session is null) return;
        var docs = App.Services.GetRequiredService<DocumentsViewModel>();
        docs.Initialize(_session, Username);
        _nav.NavigateTo(docs);
        _ = docs.LoadAsync();
    }

    [RelayCommand]
    private void SignOut() => _nav.NavigateTo<LoginViewModel>();
}
