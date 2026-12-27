using System.Collections.ObjectModel;
using System.Linq;
using AI_ZT_G.UI.Infrastructure;
using AIZTG.Core.Models;
using AIZTG.Data.Entities;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;

namespace AI_ZT_G.UI.ViewModels;

public sealed partial class AdminShellViewModel : ViewModelBase
{
    // Singleton-via-static: only one admin shell is visible at a time, so inner pages
    // can ask Current to switch nav items without a full mediator service.
    public static AdminShellViewModel? Current { get; private set; }

    private readonly INavigationService _nav;

    public AdminShellViewModel(INavigationService nav)
    {
        _nav = nav;
        NavItems = new ObservableCollection<AdminNavItem>
        {
            new("Dashboard",            "ViewDashboardOutline", typeof(SecurityDashboardViewModel)),
            new("Access Logs",          "ClipboardTextOutline", typeof(AccessLogsViewModel)),
            new("Anomaly Events",       "AlertOctagonOutline",  typeof(AnomalyEventsViewModel)),
            new("Network Monitor",      "LanConnect",           typeof(NetworkMonitorViewModel)),
            new("Intrusion Detection",  "ShieldSearch",         typeof(IntrusionDetectionViewModel)),
            new("IP Scanner",           "MagnifyScan",          typeof(IpScannerViewModel)),
            new("Users",                "AccountGroupOutline",  typeof(UserManagementViewModel)),
            new("Documents",            "FileMultipleOutline",  typeof(DocumentManagementViewModel)),
            new("Policy",               "ScaleBalance",         typeof(PolicyManagerViewModel)),
            new("AI Insights",          "Brain",                typeof(AiInsightsViewModel)),
        };
    }

    public ObservableCollection<AdminNavItem> NavItems { get; }

    [ObservableProperty] private AdminNavItem? _selectedNavItem;
    [ObservableProperty] private ViewModelBase? _currentAdminPage;
    [ObservableProperty] private string _username = string.Empty;
    [ObservableProperty] private string _sessionIdShort = string.Empty;
    [ObservableProperty] private string _role = string.Empty;
    [ObservableProperty] private bool _isPaneOpen = true;

    public void Initialize(SessionToken session, string username, EmployeeRole role)
    {
        Current        = this;
        Username       = username;
        SessionIdShort = session.SessionId.ToString("N")[..8] + "...";
        Role           = role.ToString();
        SelectedNavItem = NavItems[0];
    }

    public void NavigateTo<TViewModel>() where TViewModel : ViewModelBase
    {
        var target = NavItems.FirstOrDefault(n => n.ViewModelType == typeof(TViewModel));
        if (target is not null) SelectedNavItem = target;
    }

    partial void OnSelectedNavItemChanged(AdminNavItem? value)
    {
        if (value is null) return;
        var vm = (ViewModelBase)App.Services.GetRequiredService(value.ViewModelType);
        if (vm is IAdminPage page) page.OnActivated(Username);
        CurrentAdminPage = vm;
    }

    [RelayCommand]
    private void TogglePane() => IsPaneOpen = !IsPaneOpen;

    [RelayCommand]
    private void SignOut()
    {
        Current = null;
        _nav.NavigateTo<LoginViewModel>();
    }
}

public sealed record AdminNavItem(string Title, string IconKind, System.Type ViewModelType);

public interface IAdminPage
{
    void OnActivated(string username);
}
