using System;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using AI_ZT_G.UI.ViewModels;
using AI_ZT_G.UI.Views;
using Microsoft.Extensions.DependencyInjection;

namespace AI_ZT_G.UI;

public sealed class ViewLocator : IDataTemplate
{
    public Control Build(object? data) => data switch
    {
        LoginViewModel             => Resolve<LoginView>(),
        MfaViewModel               => Resolve<MfaView>(),
        EmployeeHomeViewModel      => Resolve<EmployeeHomeView>(),
        DocumentsViewModel         => Resolve<DocumentsView>(),
        AdminShellViewModel        => Resolve<AdminShellView>(),
        SecurityDashboardViewModel => Resolve<SecurityDashboardView>(),
        AccessLogsViewModel        => Resolve<Views.Admin.AccessLogsView>(),
        AnomalyEventsViewModel     => Resolve<Views.Admin.AnomalyEventsView>(),
        NetworkMonitorViewModel    => Resolve<Views.Admin.NetworkMonitorView>(),
        IntrusionDetectionViewModel=> Resolve<Views.Admin.IntrusionDetectionView>(),
        IpScannerViewModel         => Resolve<Views.Admin.IpScannerView>(),
        UserManagementViewModel    => Resolve<Views.Admin.UserManagementView>(),
        DocumentManagementViewModel=> Resolve<Views.Admin.DocumentManagementView>(),
        PolicyManagerViewModel     => Resolve<Views.Admin.PolicyManagerView>(),
        AiInsightsViewModel        => Resolve<Views.Admin.AiInsightsView>(),
        _                          => new TextBlock { Text = $"No view for {data?.GetType().Name ?? "null"}" }
    };

    public bool Match(object? data) => data is ViewModelBase;

    private static Control Resolve<TView>() where TView : Control =>
        App.Services.GetRequiredService<TView>();
}
