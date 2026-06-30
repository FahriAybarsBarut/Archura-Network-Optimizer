using ArchuraNetworkOptimizer.Models;
using ArchuraNetworkOptimizer.UI;

namespace ArchuraNetworkOptimizer.Services;

public sealed class NetworkOptimizerModuleService(
    NetworkDiagnosticsService diagnosticsService,
    DnsBenchmarkService dnsBenchmarkService,
    MtuOptimizerService mtuOptimizerService,
    BufferbloatAnalyzerService bufferbloatAnalyzerService,
    BandwidthMonitorService bandwidthMonitorService,
    OperatorProfileService operatorProfileService,
    OperatorDetectionService operatorDetectionService,
    CgnatDetectionService cgnatDetectionService,
    OperatorRecommendationEngine recommendationEngine)
{
    private readonly NetworkDiagnosticsService _diagnosticsService = diagnosticsService;
    private readonly DnsBenchmarkService _dnsBenchmarkService = dnsBenchmarkService;
    private readonly MtuOptimizerService _mtuOptimizerService = mtuOptimizerService;
    private readonly BufferbloatAnalyzerService _bufferbloatAnalyzerService = bufferbloatAnalyzerService;
    private readonly BandwidthMonitorService _bandwidthMonitorService = bandwidthMonitorService;
    private readonly OperatorProfileService _operatorProfileService = operatorProfileService;
    private readonly OperatorDetectionService _operatorDetectionService = operatorDetectionService;
    private readonly CgnatDetectionService _cgnatDetectionService = cgnatDetectionService;
    private readonly OperatorRecommendationEngine _recommendationEngine = recommendationEngine;

    public async Task<NetworkOptimizerTabViewModel> BuildTabAsync(
        NetworkGoal goal,
        string selectedOperatorId = "auto",
        string? wanIp = null,
        CancellationToken cancellationToken = default)
    {
        var health = await _diagnosticsService.RunQuickHealthCheckAsync(cancellationToken: cancellationToken).ConfigureAwait(false);
        var dnsResults = await _dnsBenchmarkService.RunBenchmarkAsync(cancellationToken: cancellationToken).ConfigureAwait(false);
        var mtu = await _mtuOptimizerService.RunPathMtuDiscoveryAsync(cancellationToken: cancellationToken).ConfigureAwait(false);
        var bufferbloat = _bufferbloatAnalyzerService.BuildReport(health.AveragePingMs, health.AveragePingMs + 15, health.AveragePingMs + 20);
        var processes = await _bandwidthMonitorService.GetActiveProcessBandwidthAsync(cancellationToken).ConfigureAwait(false);

        var config = await _operatorProfileService.LoadAsync(cancellationToken).ConfigureAwait(false);
        var detected = await _operatorDetectionService.DetectAsync(wanIp, cancellationToken).ConfigureAwait(false);

        var profile = ResolveProfile(config, selectedOperatorId, detected.DetectedOperatorName);
        var cgnat = _cgnatDetectionService.Detect(detected.PublicIp, detected.WanIp);

        var recommendation = _recommendationEngine.BuildReport(
            profile,
            health,
            dnsResults,
            mtu,
            bufferbloat,
            cgnat,
            health.ActiveNetworkServices,
            goal,
            new PacketLossAnalysis { ExternalPacketLossPercent = health.PacketLossPercent });

        return new NetworkOptimizerTabViewModel
        {
            GeneralStatus = new GeneralStatusCard
            {
                ActiveAdapter = health.ActiveAdapterName,
                ConnectionType = health.ConnectionType,
                DnsServers = health.DnsServers,
                AveragePing = health.AveragePingMs,
                Jitter = health.JitterMs,
                PacketLossPercent = health.PacketLossPercent,
                Mtu = health.Mtu,
                HealthScore = health.HealthScore
            },
            BackgroundUsage = new BackgroundUsageCard
            {
                Processes = processes
            },
            Recommendations = new RecommendationCard
            {
                Items = recommendation.Actions
            },
            OperatorProfile = new OperatorProfileCard()
        };
    }

    private static OperatorProfile ResolveProfile(
        OperatorProfilesConfig config,
        string selectedOperatorId,
        string detectedOperatorName)
    {
        if (!string.Equals(selectedOperatorId, "auto", StringComparison.OrdinalIgnoreCase))
        {
            var explicitProfile = config.Profiles.FirstOrDefault(p =>
                string.Equals(p.Id, selectedOperatorId, StringComparison.OrdinalIgnoreCase));
            if (explicitProfile is not null)
            {
                return explicitProfile;
            }
        }

        var autoMatch = config.Profiles.FirstOrDefault(p =>
            p.DisplayName.Contains(detectedOperatorName, StringComparison.OrdinalIgnoreCase));
        if (autoMatch is not null)
        {
            return autoMatch;
        }

        return config.Profiles.FirstOrDefault() ?? new OperatorProfile
        {
            Id = "custom-fallback",
            DisplayName = "Custom / Unknown",
            Category = new[] { OperatorCategory.Fixed },
            DefaultDnsCandidates = new[] { "1.1.1.1", "8.8.8.8" },
            AlternativeDnsCandidates = new[] { "9.9.9.9" },
            MtuStrategy = MtuStrategy.TestAndSuggest,
            DohPreference = DohPreference.TestFirst,
            Ipv6Recommendation = Ipv6Recommendation.TestFirst,
            CommonIssues = new[] { "Otomatik profil bulunamadi. Tam tanilama ile ilerleyin." }
        };
    }
}
