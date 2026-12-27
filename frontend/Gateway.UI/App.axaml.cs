using System;
using System.IO;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Data.Core.Plugins;
using Avalonia.Markup.Xaml;
using AI_ZT_G.UI.Infrastructure;
using AI_ZT_G.UI.ViewModels;
using AI_ZT_G.UI.Views;
using AIZTG.Core.AI;
using AIZTG.Core.Network;
using AIZTG.Core.Security;
using AIZTG.Core.TrustScore;
using AIZTG.Core.ZeroTrust;
using AIZTG.Core.ZeroTrust.PIPs;
using AIZTG.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AI_ZT_G.UI;

public partial class App : Application
{
    public static IServiceProvider Services { get; private set; } = null!;

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        // CRITICAL: remove Avalonia's default DataAnnotations validator so CommunityToolkit's
        // ObservableValidator doesn't produce duplicate errors. See Avalonia docs — DI guide.
        BindingPlugins.DataValidators.RemoveAt(0);

        var dbPath    = ResolveDbPath();
        var modelPath = ResolveModelPath();
        var connStr   = $"Data Source={dbPath}";

        var weights = LoadPolicyWeights(connStr);

        var services = new ServiceCollection();
        services.AddDbContext<AppDbContext>(opt => opt.UseSqlite(connStr));

        services.AddSingleton(weights);
        services.AddSingleton<ITrustScoreEngine, TrustScoreEngine>();
        services.AddSingleton<IAnomalyDetector, AnomalyDetector>();
        services.AddSingleton<INetworkAnomalyDetector, NetworkAnomalyDetector>();

        services.AddScoped<IIdentityPIP,            IdentityPIP>();
        services.AddScoped<IDevicePIP,              DevicePIP>();
        services.AddScoped<ILocationPIP,            LocationPIP>();
        services.AddScoped<IBehaviorPIP,            BehaviorPIP>();
        services.AddScoped<IThreatIntelPIP,         ThreatIntelPIP>();
        services.AddScoped<IPolicyEngine,           PolicyEngine>();
        services.AddScoped<IPolicyAdministrator,    PolicyAdministrator>();
        services.AddScoped<IPolicyEnforcementPoint, PolicyEnforcementPoint>();
        services.AddScoped<IAuthService,            AuthService>();
        services.AddScoped<IOtpService,             OtpService>();
        services.AddScoped<ISessionManager,         SessionManager>();
        services.AddScoped<IUserAdminService,       UserAdminService>();
        services.AddScoped<IDocumentScanner,        DocumentScanner>();
        services.AddScoped<IDocumentUploadService,  DocumentUploadService>();
        services.AddScoped<NetworkScanLogger>();
        services.AddScoped<IPingService,            PingService>();
        services.AddScoped<IPortScanner,            PortScanner>();
        services.AddScoped<IHostnameResolver,       HostnameResolver>();
        services.AddScoped<IIntrusionDetector,      IntrusionDetector>();

        services.AddSingleton<INavigationService,   NavigationService>();
        services.AddSingleton<INotificationService, NotificationService>();
        services.AddSingleton<IPostAuthRouter,      PostAuthRouter>();

        services.AddTransient<MainWindowViewModel>();
        services.AddTransient<LoginViewModel>();
        services.AddTransient<MfaViewModel>();
        services.AddTransient<EmployeeHomeViewModel>();
        services.AddTransient<DocumentsViewModel>();
        services.AddTransient<AdminShellViewModel>();
        services.AddTransient<SecurityDashboardViewModel>();
        services.AddTransient<AccessLogsViewModel>();
        services.AddTransient<AnomalyEventsViewModel>();
        services.AddTransient<NetworkMonitorViewModel>();
        services.AddTransient<IntrusionDetectionViewModel>();
        services.AddTransient<IpScannerViewModel>();
        services.AddTransient<UserManagementViewModel>();
        services.AddTransient<DocumentManagementViewModel>();
        services.AddTransient<PolicyManagerViewModel>();
        services.AddTransient<AiInsightsViewModel>();

        services.AddTransient<MainWindow>();
        services.AddTransient<LoginView>();
        services.AddTransient<MfaView>();
        services.AddTransient<EmployeeHomeView>();
        services.AddTransient<DocumentsView>();
        services.AddTransient<AdminShellView>();
        services.AddTransient<SecurityDashboardView>();
        services.AddTransient<Views.Admin.AccessLogsView>();
        services.AddTransient<Views.Admin.AnomalyEventsView>();
        services.AddTransient<Views.Admin.NetworkMonitorView>();
        services.AddTransient<Views.Admin.IntrusionDetectionView>();
        services.AddTransient<Views.Admin.IpScannerView>();
        services.AddTransient<Views.Admin.UserManagementView>();
        services.AddTransient<Views.Admin.DocumentManagementView>();
        services.AddTransient<Views.Admin.PolicyManagerView>();
        services.AddTransient<Views.Admin.AiInsightsView>();

        Services = services.BuildServiceProvider();

        TryLoadAnomalyModel(modelPath);
        TryLoadNetworkModel(ResolveNetworkModelPath());

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var main = Services.GetRequiredService<MainWindow>();
            main.DataContext = Services.GetRequiredService<MainWindowViewModel>();
            desktop.MainWindow = main;
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static string ResolveDbPath()
    {
        var backendDb = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory, "..", "..", "..", "..", "..",
            "backend", "Gateway.ConsoleTest", "bin", "Debug", "net8.0", "aiztg.db"));
        return File.Exists(backendDb) ? backendDb : Path.Combine(AppContext.BaseDirectory, "aiztg.db");
    }

    public static string ResolveModelPath()
    {
        var backendModel = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory, "..", "..", "..", "..", "..",
            "backend", "Gateway.ConsoleTest", "bin", "Debug", "net8.0", "model.zip"));
        return File.Exists(backendModel) ? backendModel : Path.Combine(AppContext.BaseDirectory, "model.zip");
    }

    public static string ResolveNetworkModelPath()
    {
        var backendModel = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory, "..", "..", "..", "..", "..",
            "backend", "Gateway.ConsoleTest", "bin", "Debug", "net8.0", "network-model.zip"));
        return File.Exists(backendModel) ? backendModel : Path.Combine(AppContext.BaseDirectory, "network-model.zip");
    }

    private static PolicyWeights LoadPolicyWeights(string connStr)
    {
        var opts = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connStr).Options;
        using var db = new AppDbContext(opts);
        return new PolicyWeightsLoader(db).LoadAsync().GetAwaiter().GetResult();
    }

    private static void TryLoadAnomalyModel(string modelPath)
    {
        if (!File.Exists(modelPath)) return;
        var detector = Services.GetRequiredService<IAnomalyDetector>();
        detector.Load(modelPath);
    }

    private static void TryLoadNetworkModel(string modelPath)
    {
        if (!File.Exists(modelPath)) return;
        var detector = Services.GetRequiredService<INetworkAnomalyDetector>();
        detector.Load(modelPath);
    }
}
