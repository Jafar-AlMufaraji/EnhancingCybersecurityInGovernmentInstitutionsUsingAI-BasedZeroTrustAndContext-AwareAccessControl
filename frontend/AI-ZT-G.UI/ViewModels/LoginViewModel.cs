using System;
using System.Threading.Tasks;
using AI_ZT_G.UI.Infrastructure;
using AIZTG.Core.Models;
using AIZTG.Core.Security;
using AIZTG.Core.ZeroTrust;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;

namespace AI_ZT_G.UI.ViewModels;

public sealed partial class LoginViewModel : ViewModelBase
{
    private readonly IServiceScopeFactory _scopes;
    private readonly INavigationService _nav;
    private readonly INotificationService _notifications;
    private readonly IPostAuthRouter _router;

    public LoginViewModel(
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

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(LoginCommand))]
    private string _username = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(LoginCommand))]
    private string _password = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(LoginCommand))]
    private bool _isBusy;

    [ObservableProperty] private string? _errorMessage;

    private bool CanLogin() =>
        !IsBusy && Username.Length >= 3 && Password.Length >= 8;

    [RelayCommand(CanExecute = nameof(CanLogin))]
    private async Task LoginAsync()
    {
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            await using var scope = _scopes.CreateAsyncScope();
            var sp   = scope.ServiceProvider;
            var auth = sp.GetRequiredService<IAuthService>();
            var pep  = sp.GetRequiredService<IPolicyEnforcementPoint>();

            var clientIp = LocalIp.Get();
            var authResult = await auth.AuthenticateAsync(Username, Password, clientIp);
            if (!authResult.CredentialsValid)
            {
                ErrorMessage = authResult.FailureReason ?? "Invalid credentials";
                _notifications.ShowError("Sign-in failed", ErrorMessage);
                return;
            }

            var ctx = new AccessContext(
                EmployeeId:        authResult.EmployeeId!.Value,
                Username:          Username,
                ClientIp:          clientIp,
                DeviceFingerprint: DeviceFingerprint.Current(),
                DeviceId:          null,
                TimestampUtc:      DateTime.UtcNow,
                UserAgent:         "AI-ZT-G.UI/1.0");

            var result = await pep.EvaluateAsync(ctx);
            await RouteDecisionAsync(result, authResult.EmployeeId.Value);
        }
        finally { IsBusy = false; }
    }

    private async Task RouteDecisionAsync(PolicyEnforcementResult result, int employeeId)
    {
        switch (result.Kind)
        {
            case AccessDecisionKind.Allow:
                _notifications.ShowSuccess("Access granted", $"Trust score {result.Decision.Breakdown.Final:F1}");
                await _router.NavigateHomeAsync(result.Session!, Username, result.Decision);
                break;

            case AccessDecisionKind.Mfa:
                _notifications.ShowWarning("MFA required", $"Trust {result.Decision.Breakdown.Final:F1} — verify OTP");
                var mfa = App.Services.GetRequiredService<MfaViewModel>();
                mfa.Initialize(employeeId, Username, result.OtpCodeForPoC, result.Decision);
                _nav.NavigateTo(mfa);
                break;

            case AccessDecisionKind.Deny:
                ErrorMessage = result.DenyMessage ?? "Access denied";
                _notifications.ShowError("Access denied", ErrorMessage);
                break;
        }
    }
}
