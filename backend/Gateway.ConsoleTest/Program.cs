using AIZTG.ConsoleTest.Scenarios;
using AIZTG.ConsoleTest.Scenarios.Demo;
using AIZTG.Core.AI;
using AIZTG.Core.Network;
using AIZTG.Core.Security;
using AIZTG.Core.TrustScore;
using AIZTG.Core.ZeroTrust;
using AIZTG.Core.ZeroTrust.PIPs;
using AIZTG.Data;
using AIZTG.Data.Seeders;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

var command = args.Length > 0 ? args[0].ToLowerInvariant() : "help";

var dbPath            = Path.Combine(AppContext.BaseDirectory, "aiztg.db");
var modelPath         = Path.Combine(AppContext.BaseDirectory, "model.zip");
var networkModelPath  = Path.Combine(AppContext.BaseDirectory, "network-model.zip");
var connString        = $"Data Source={dbPath}";

// Commands that hit ZT engine/PIPs need PolicyWeights from DB up front.
var needsWeights = command is "scenario-allow" or "scenario-mfa" or "scenario-deny"
                           or "behavior-ml" or "seed-traffic" or "seed-demo";
var weights      = needsWeights ? await LoadPolicyWeightsAsync(connString) : new PolicyWeights();

var services = new ServiceCollection();
services.AddDbContext<AppDbContext>(opt => opt.UseSqlite(connString));

// Phase 1
services.AddScoped<DataSeeder>();
services.AddScoped<Phase1SeedScenario>();

// Phase 2 — TrustScore
services.AddScoped<PolicyWeightsLoader>();
services.AddSingleton(weights);
services.AddSingleton<ITrustScoreEngine, TrustScoreEngine>();

// Phase 2 — PIPs
services.AddScoped<IIdentityPIP,    IdentityPIP>();
services.AddScoped<IDevicePIP,      DevicePIP>();
services.AddScoped<ILocationPIP,    LocationPIP>();
services.AddScoped<IBehaviorPIP,    BehaviorPIP>();
services.AddScoped<IThreatIntelPIP, ThreatIntelPIP>();

// Phase 2 — ZT engine
services.AddScoped<IPolicyEngine,           PolicyEngine>();
services.AddScoped<IPolicyAdministrator,    PolicyAdministrator>();
services.AddScoped<IPolicyEnforcementPoint, PolicyEnforcementPoint>();

// Phase 2 — Security
services.AddScoped<IAuthService,    AuthService>();
services.AddScoped<IOtpService,     OtpService>();
services.AddScoped<ISessionManager, SessionManager>();

// Phase 3 — AI (singleton: model + PredictionEngine loaded once; DbContext resolved per-TrainAsync via IServiceScopeFactory)
services.AddSingleton<IAnomalyDetector,        AnomalyDetector>();
services.AddSingleton<INetworkAnomalyDetector, NetworkAnomalyDetector>();

// Phase 3 — Network
services.AddScoped<NetworkScanLogger>();
services.AddScoped<IPingService,       PingService>();
services.AddScoped<IPortScanner,       PortScanner>();
services.AddScoped<IHostnameResolver,  HostnameResolver>();
services.AddScoped<IIntrusionDetector, IntrusionDetector>();

// Document upload pipeline — heuristic scanner + registrar.
services.AddScoped<IDocumentScanner,       DocumentScanner>();
services.AddScoped<IDocumentUploadService, DocumentUploadService>();

// Scenarios
services.AddScoped<Phase2AllowScenario>();
services.AddScoped<Phase2MfaScenario>();
services.AddScoped<Phase2DenyScenario>();
services.AddScoped<Phase3TrainMlScenario>();
services.AddScoped<Phase3TrainNetworkMlScenario>();
services.AddScoped<Phase3ScanNetworkScenario>();
services.AddScoped<Phase3BruteForceScenario>();
services.AddScoped<Phase3BehaviorMlScenario>();
services.AddScoped<Phase3DocScanScenario>();

// Demo seed scenarios (populate UI pages with varied rows)
services.AddScoped<AccessTrafficScenario>();
services.AddScoped<AnomalyEventSeedScenario>();
services.AddScoped<NetworkLogSeedScenario>();
services.AddScoped<DemoSeedScenario>();

await using var provider = services.BuildServiceProvider();

// Attempt to load existing models at startup so scenarios see IsLoaded=true when files exist.
provider.GetRequiredService<IAnomalyDetector>().Load(modelPath);
provider.GetRequiredService<INetworkAnomalyDetector>().Load(networkModelPath);

switch (command)
{
    case "seed":
    {
        using var scope = provider.CreateScope();
        await scope.ServiceProvider.GetRequiredService<Phase1SeedScenario>().RunAsync();
        return 0;
    }
    case "verify":
    {
        using var scope = provider.CreateScope();
        await scope.ServiceProvider.GetRequiredService<Phase1SeedScenario>().VerifyAsync();
        return 0;
    }
    case "scenario-allow":
    {
        using var scope = provider.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<Phase2AllowScenario>().RunAsync();
    }
    case "scenario-mfa":
    {
        using var scope = provider.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<Phase2MfaScenario>().RunAsync();
    }
    case "scenario-deny":
    {
        using var scope = provider.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<Phase2DenyScenario>().RunAsync();
    }
    case "train-ml":
    {
        using var scope = provider.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<Phase3TrainMlScenario>().RunAsync(modelPath);
    }
    case "train-network-ml":
    {
        using var scope = provider.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<Phase3TrainNetworkMlScenario>().RunAsync(networkModelPath);
    }
    case "scan-network":
    {
        using var scope = provider.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<Phase3ScanNetworkScenario>().RunAsync();
    }
    case "brute-force":
    {
        using var scope = provider.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<Phase3BruteForceScenario>().RunAsync();
    }
    case "behavior-ml":
    {
        using var scope = provider.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<Phase3BehaviorMlScenario>().RunAsync();
    }
    case "scan-doc":
    {
        using var scope = provider.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<Phase3DocScanScenario>().RunAsync();
    }
    case "seed-traffic":
    {
        using var scope = provider.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<AccessTrafficScenario>().RunAsync();
    }
    case "seed-anomalies":
    {
        using var scope = provider.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<AnomalyEventSeedScenario>().RunAsync();
    }
    case "seed-network":
    {
        using var scope = provider.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<NetworkLogSeedScenario>().RunAsync();
    }
    case "seed-demo":
    {
        using var scope = provider.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<DemoSeedScenario>().RunAsync();
    }
    case "reset":
    {
        if (File.Exists(dbPath))
        {
            File.Delete(dbPath);
            Console.WriteLine($"[RESET ] Deleted {dbPath}");
        }
        else
        {
            Console.WriteLine($"[RESET ] No database found at {dbPath}");
        }
        if (File.Exists(modelPath))
        {
            File.Delete(modelPath);
            Console.WriteLine($"[RESET ] Deleted {modelPath}");
        }
        var modelMeta = modelPath + ".meta.json";
        if (File.Exists(modelMeta))
        {
            File.Delete(modelMeta);
            Console.WriteLine($"[RESET ] Deleted {modelMeta}");
        }
        if (File.Exists(networkModelPath))
        {
            File.Delete(networkModelPath);
            Console.WriteLine($"[RESET ] Deleted {networkModelPath}");
        }
        var networkMeta = networkModelPath + ".meta.json";
        if (File.Exists(networkMeta))
        {
            File.Delete(networkMeta);
            Console.WriteLine($"[RESET ] Deleted {networkMeta}");
        }
        return 0;
    }
    default:
        Console.WriteLine("Enhancing Cybersecurity in Government Institutions Using AI-Based Zero Trust and context-aware access control ConsoleTest");
        Console.WriteLine("  seed             — Phase 1: create + seed DB");
        Console.WriteLine("  verify           — Phase 1: report row counts");
        Console.WriteLine("  scenario-allow   — Phase 2: normal login → Allow");
        Console.WriteLine("  scenario-mfa     — Phase 2: suspicious → Mfa");
        Console.WriteLine("  scenario-deny    — Phase 2: threat IP → Deny");
        Console.WriteLine("  train-ml         — Phase 3: train login RandomizedPCA, save model.zip");
        Console.WriteLine("  train-network-ml — Phase 3: train network RandomizedPCA, save network-model.zip");
        Console.WriteLine("  scan-network     — Phase 3: ping + port-scan + resolve localhost");
        Console.WriteLine("  brute-force      — Phase 3: inject failures + run IntrusionDetector");
        Console.WriteLine("  behavior-ml      — Phase 3: BehaviorPIP rules-only vs ML-blended");
        Console.WriteLine("  scan-doc         — Phase 3: 3 in-memory buffers through the heuristic document scanner");
        Console.WriteLine("  seed-traffic     — Demo: 62 varied logins through PEP (8 labeled batches)");
        Console.WriteLine("  seed-anomalies   — Demo: IDS-style AnomalyEvents (brute/portscan/ML/new-device)");
        Console.WriteLine("  seed-network     — Demo: Ping + PortScan + Resolve history");
        Console.WriteLine("  seed-demo        — Demo: run all three seeders in order");
        Console.WriteLine("  reset            — delete DB + model.zip + network-model.zip + meta sidecars");
        return 1;
}

static async Task<PolicyWeights> LoadPolicyWeightsAsync(string connString)
{
    var opts = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connString).Options;
    await using var db = new AppDbContext(opts);
    return await new PolicyWeightsLoader(db).LoadAsync();
}
