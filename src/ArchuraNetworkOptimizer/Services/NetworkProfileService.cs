using ArchuraNetworkOptimizer.Models;
using ArchuraNetworkOptimizer.Utilities;

namespace ArchuraNetworkOptimizer.Services;

public sealed class NetworkProfileService(
    TcpOptimizerService tcpOptimizerService,
    MtuOptimizerService mtuOptimizerService,
    NetworkDiagnosticsService diagnosticsService,
    ICommandExecutor commandExecutor)
{
    private readonly TcpOptimizerService _tcpOptimizerService = tcpOptimizerService;
    private readonly MtuOptimizerService _mtuOptimizerService = mtuOptimizerService;
    private readonly NetworkDiagnosticsService _diagnosticsService = diagnosticsService;
    private readonly ICommandExecutor _commandExecutor = commandExecutor;
    private readonly List<ProfileApplicationRecord> _history = [];

    public IReadOnlyList<ProfileApplicationRecord> History => _history.ToArray();

    public NetworkOptimizationProfile BuildProfile(string name)
    {
        return name switch
        {
            "Gaming Low Latency" => BuildGamingLowLatencyProfile(),
            "Gaming Aggressive" => BuildGamingAggressiveProfile(),
            "Download/Upload Throughput" => BuildThroughputProfile(),
            "Discord Stability" => BuildDiscordProfile(),
            "Default Windows" => BuildDefaultWindowsProfile(),
            _ => BuildCustomBaselineProfile(name)
        };
    }

    public NetworkChangePlan CreateDryRunPlan(NetworkOptimizationProfile profile)
    {
        var commands = profile.Changes.SelectMany(c => c.Commands).ToArray();
        var rollback = profile.Changes.SelectMany(c => c.RollbackCommands).ToArray();
        var registry = profile.Changes.SelectMany(c => c.RegistryChanges).ToDictionary(k => k.Key, v => v.Value);

        return new NetworkChangePlan
        {
            Title = $"{profile.Name} (Dry Run)",
            Description = profile.Description,
            Commands = commands,
            RegistryChanges = registry,
            RollbackCommands = rollback,
            FilesTouched = Array.Empty<string>(),
            ServicesAffected = profile.Changes.SelectMany(c => c.ServicesAffected).Distinct().ToArray(),
            RequiresReboot = profile.RequiresRestart
        };
    }

    public async Task<IReadOnlyList<CommandExecutionResult>> ApplyProfileAsync(
        NetworkOptimizationProfile profile,
        bool dryRun = false,
        CancellationToken cancellationToken = default)
    {
        var results = new List<CommandExecutionResult>();

        foreach (var change in profile.Changes)
        {
            foreach (var command in change.Commands)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var result = await _commandExecutor.ExecuteAsync(command, dryRun, cancellationToken).ConfigureAwait(false);
                results.Add(result);
            }
        }

        _history.Add(new ProfileApplicationRecord
        {
            AppliedAt = DateTimeOffset.UtcNow,
            ProfileName = profile.Name,
            DryRun = dryRun,
            Commands = profile.Changes.SelectMany(c => c.Commands).ToArray()
        });

        return results;
    }

    public IReadOnlyList<string> DetectConflictsWithDpiOrTunnelModules()
    {
        var activeServices = _diagnosticsService.DetectActiveTunnelOrProxyProcesses();
        if (activeServices.Count == 0)
        {
            return Array.Empty<string>();
        }

        return
        [
            "Sistemde aktif tunel/VPN/proxy servisleri tespit edildi.",
            "Oyun hedefinde sistem geneli bypass yerine uygulama bazli split tunneling onerilir.",
            $"Aktif servisler: {string.Join(", ", activeServices)}"
        ];
    }

    private NetworkOptimizationProfile BuildGamingLowLatencyProfile()
    {
        var tcpPlan = _tcpOptimizerService.BuildSafeProfilePlan();
        var proxyPlan = new NetworkChangePlan
        {
            Title = "Proxy Kontrolu",
            Description = "Gereksiz WinHTTP proxy temizligi.",
            Commands = new[]
            {
                "netsh winhttp show proxy",
                "netsh winhttp reset proxy"
            },
            RollbackCommands = new[] { "netsh winhttp import proxy source=ie" }
        };

        return new NetworkOptimizationProfile
        {
            Name = "Gaming Low Latency",
            Description = "Daha stabil ping/jitter icin guvenli ayarlar ve proxy/tunel cakisma kontrolu.",
            Mode = "Gaming",
            Changes = new[] { tcpPlan, proxyPlan },
            RiskLevel = RiskLevel.Low,
            RequiresRestart = false,
            RequiresAdmin = true,
            RollbackSteps = new[]
            {
                "Varsayilan Windows profiline don.",
                "Eski DNS/MTU ayarlarini geri yukle."
            }
        };
    }

    private NetworkOptimizationProfile BuildGamingAggressiveProfile()
    {
        var tcpPlan = _tcpOptimizerService.BuildAggressiveProfilePlan();

        return new NetworkOptimizationProfile
        {
            Name = "Gaming Aggressive",
            Description = "Daha agresif TCP/multimedia ayarlari. Her sistemde ayni sonuc beklenmez.",
            Mode = "Gaming",
            Changes = new[] { tcpPlan },
            RiskLevel = RiskLevel.Medium,
            RequiresRestart = false,
            RequiresAdmin = true,
            RollbackSteps = new[]
            {
                "Default Windows profiline don.",
                "Gerekirse tek tek rollback komutlarini calistir."
            }
        };
    }

    private NetworkOptimizationProfile BuildThroughputProfile()
    {
        var tcpPlan = _tcpOptimizerService.BuildSafeProfilePlan();
        var snapshot = _diagnosticsService.GetActiveNetworkSnapshot();
        var mtuPlan = _mtuOptimizerService.BuildMtuChangePlan(snapshot.AdapterName, snapshot.Mtu == 0 ? 1500 : snapshot.Mtu);

        return new NetworkOptimizationProfile
        {
            Name = "Download/Upload Throughput",
            Description = "Maksimum throughput icin guvenli TCP ve MTU dogrulama adimlari.",
            Mode = "Throughput",
            Changes = new[] { tcpPlan, mtuPlan },
            RiskLevel = RiskLevel.Low,
            RequiresRestart = false,
            RequiresAdmin = true,
            RollbackSteps = new[]
            {
                "Varsayilan Windows profiline don.",
                "MTU rollback komutunu uygula."
            }
        };
    }

    private NetworkOptimizationProfile BuildDiscordProfile()
    {
        var tcpPlan = _tcpOptimizerService.BuildSafeProfilePlan();
        var dnsPlan = new NetworkChangePlan
        {
            Title = "DNS Test-First",
            Description = "Discord ve gercek-zamanli iletisim icin dusuk gecikmeli DNS secimi.",
            Commands = new[]
            {
                "Write-Output 'Run DNS benchmark before applying DNS changes.'"
            },
            RollbackCommands = new[]
            {
                "Write-Output 'Restore DNS from DHCP if needed.'"
            }
        };

        return new NetworkOptimizationProfile
        {
            Name = "Discord Stability",
            Description = "Voice chat kararliligi icin DNS/test-first ve guvenli TCP ayarlari.",
            Mode = "Discord",
            Changes = new[] { tcpPlan, dnsPlan },
            RiskLevel = RiskLevel.Low,
            RequiresRestart = false,
            RequiresAdmin = true,
            RollbackSteps = new[] { "DNS'i DHCP moduna geri al." }
        };
    }

    private NetworkOptimizationProfile BuildDefaultWindowsProfile()
    {
        var plan = _tcpOptimizerService.BuildDefaultProfilePlan();
        return new NetworkOptimizationProfile
        {
            Name = "Default Windows",
            Description = "Yapilan optimizasyonlari varsayilan Windows davranisina geri yaklastirir.",
            Mode = "Reset",
            Changes = new[] { plan },
            RiskLevel = RiskLevel.Low,
            RequiresRestart = false,
            RequiresAdmin = true,
            RollbackSteps = Array.Empty<string>()
        };
    }

    private static NetworkOptimizationProfile BuildCustomBaselineProfile(string name) =>
        new()
        {
            Name = name,
            Description = "Custom profile. Uygulamadan once dry-run planini inceleyin.",
            Mode = "Custom",
            Changes = Array.Empty<NetworkChangePlan>(),
            RiskLevel = RiskLevel.Medium,
            RequiresAdmin = true,
            RequiresRestart = false,
            RollbackSteps = Array.Empty<string>()
        };
}
