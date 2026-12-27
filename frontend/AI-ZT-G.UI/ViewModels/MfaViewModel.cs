using System.Threading.Tasks;
using AI_ZT_G.UI.Infrastructure;
using AIZTG.Core.Models;
using AIZTG.Core.Security;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;

namespace AI_ZT_G.UI.ViewModels;

public sealed partial class MfaViewModel : ViewModelBase
{
    private readonly IServiceScopeFactory _scopes;
    private readonly INavigationService _nav;
    private readonly INotificationService _notifications;
    private readonly IPostAuthRouter _router;

    private int _employeeId;
    private PolicyDecision? _decision;

    public MfaViewModel(
        IServiceScopeFactory scopes,
        INavigationService nav,
        INotificationService notifications,
        IPostAuthRouter router)
    {
        _scopes = scopes;
        _nav = nav;
        _notifications = notifications;
        _router = router;
    }

    [ObservableProperty] private string _username = string.Empty;
    [ObservableProperty] private string? _hintCode;
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(VerifyCommand))]
    private string _code = string.Empty;
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(VerifyCommand))]
    private bool _isBusy;
    [ObservableProperty] private string? _errorMessage;
    [ObservableProperty] private double _trustScore;

    public void Initialize(int employeeId, string username, string? codeForPoC, PolicyDecision decision)
    {
        _employeeId  = employeeId;
        Username     = username;
        HintCode     = codeForPoC;
        _decision    = decision;
        TrustScore   = decision.Breakdown.Final;
        Code         = string.Empty;
        ErrorMessage = null;
    }

    private bool CanVerify() => !IsBusy && Code.Length == 6;

    [RelayCommand(CanExecute = nameof(CanVerify))]
    private async Task VerifyAsync()
    {
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            await using var scope = _scopes.CreateAsyncScope();
            var sp = scope.ServiceProvider;
            var otp      = sp.GetRequiredService<IOtpService>();
            var sessions = sp.GetRequiredService<ISessionManager>();

            var ok = await otp.VerifyAsync(_employeeId, Code);
            if (!ok)
            {
                ErrorMessage = "Invalid or expired code";
                _notifications.ShowError("OTP rejected", ErrorMessage);
                return;
            }

            var token = await sessions.CreateAsync(_employeeId);
            _notifications.ShowSuccess("MFA verified", "Session issued");
            await _router.NavigateHomeAsync(token, Username, _decision!);
        }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private void Cancel() => _nav.GoBack();
}
