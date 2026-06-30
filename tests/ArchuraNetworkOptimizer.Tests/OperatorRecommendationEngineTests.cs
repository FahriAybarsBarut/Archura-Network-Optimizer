using ArchuraNetworkOptimizer.Models;
using ArchuraNetworkOptimizer.Services;

namespace ArchuraNetworkOptimizer.Tests;

public sealed class OperatorRecommendationEngineTests
{
    private readonly OperatorRecommendationEngine _engine = new();

    [Fact]
    public void PrioritizesBufferbloatWarningForDocsisProfile()
    {
        var profile = BuildProfile("kablonet-docsis", "Kablonet DOCSIS", [OperatorCategory.DOCSIS]);
        var report = _engine.BuildReport(
            profile,
            BuildHealth(),
            StableDnsResults(),
            BuildMtu(),
            new BufferbloatReport
            {
                IdlePingMs = 12,
                DownloadLoadPingMs = 70,
                UploadLoadPingMs = 88,
                SuspectedBufferbloat = true,
                Score = 58,
                Recommendations = ["Router SQM gerekli olabilir."]
            },
            BuildCgnat(false),
            Array.Empty<string>(),
            NetworkGoal.Download,
            new PacketLossAnalysis());

        Assert.Contains("Bufferbloat", report.Summary, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(report.Actions, a => a.Id == "bufferbloat-sqm");
    }

    [Fact]
    public void DoesNotRecommendAggressiveMtuOrTcpForMobileProfile()
    {
        var profile = BuildProfile("turkcell-mobile", "Turkcell Mobil", [OperatorCategory.Mobile]);
        var report = _engine.BuildReport(
            profile,
            BuildHealth(),
            StableDnsResults(),
            BuildMtu(),
            new BufferbloatReport(),
            BuildCgnat(false),
            Array.Empty<string>(),
            NetworkGoal.Gaming,
            new PacketLossAnalysis());

        Assert.Contains("Mobil profil", report.RecommendedMtuAction, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Conservative Mobile", report.RecommendedTcpProfile, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ProducesNatTypeWarningWhenCgnatDetected()
    {
        var profile = BuildProfile("superonline-fiber", "Superonline Fiber", [OperatorCategory.Fiber, OperatorCategory.CGNATLikely]);
        var report = _engine.BuildReport(
            profile,
            BuildHealth(),
            StableDnsResults(),
            BuildMtu(),
            new BufferbloatReport(),
            BuildCgnat(true),
            Array.Empty<string>(),
            NetworkGoal.Gaming,
            new PacketLossAnalysis());

        Assert.Contains("CGNAT", report.CgnatWarning, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(report.Actions, a => a.Id == "cgnat-warning");
    }

    [Fact]
    public void WhenGatewayLossExistsDnsIsNotPresentedAsMainFix()
    {
        var profile = BuildProfile("turk-telekom-vdsl", "Turk Telekom VDSL", [OperatorCategory.VDSL]);
        var report = _engine.BuildReport(
            profile,
            BuildHealth(),
            StableDnsResults(),
            BuildMtu(),
            new BufferbloatReport(),
            BuildCgnat(false),
            Array.Empty<string>(),
            NetworkGoal.Gaming,
            new PacketLossAnalysis
            {
                GatewayPacketLossPercent = 3.2,
                ExternalPacketLossPercent = 3.5
            });

        Assert.Contains("Gateway", report.Summary, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(report.Actions, a => a.Id == "local-network-fix");
        Assert.Contains("DNS", report.Actions.Single(a => a.Id == "local-network-fix").Description, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void DoesNotRecommendAutomaticDnsSwitchWhenBenchmarkInconsistent()
    {
        var profile = BuildProfile("vodafone-net", "Vodafone Net", [OperatorCategory.Fixed]);
        var report = _engine.BuildReport(
            profile,
            BuildHealth(),
            UnstableDnsResults(),
            BuildMtu(),
            new BufferbloatReport(),
            BuildCgnat(false),
            Array.Empty<string>(),
            NetworkGoal.Download,
            new PacketLossAnalysis());

        Assert.Contains("tutarsiz", report.RecommendedDns, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(report.Actions, a => a.Id == "dns-apply");
    }

    [Fact]
    public void RecommendsSplitTunnelingForGamingGoal()
    {
        var profile = BuildProfile("turknet-gigafiber", "TurkNet GigaFiber", [OperatorCategory.Fiber]);
        var report = _engine.BuildReport(
            profile,
            BuildHealth(),
            StableDnsResults(),
            BuildMtu(),
            new BufferbloatReport(),
            BuildCgnat(false),
            ["wireguard"],
            NetworkGoal.Gaming,
            new PacketLossAnalysis());

        Assert.Contains("split tunneling", report.RecommendedDpiMode, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(report.Actions, a => a.Id == "dpi-split-tunnel");
    }

    private static OperatorProfile BuildProfile(string id, string name, IReadOnlyList<OperatorCategory> categories) =>
        new()
        {
            Id = id,
            DisplayName = name,
            Category = categories,
            DefaultDnsCandidates = ["1.1.1.1", "8.8.8.8"],
            AlternativeDnsCandidates = ["9.9.9.9"],
            DohPreference = DohPreference.TestFirst,
            Ipv6Recommendation = Ipv6Recommendation.TestFirst,
            MtuStrategy = MtuStrategy.TestAndSuggest,
            GamingNotes = [],
            DownloadNotes = [],
            DpiBypassNotes = [],
            CgnatNotes = []
        };

    private static NetworkHealthReport BuildHealth() =>
        new()
        {
            ConnectionType = "Ethernet",
            PacketLossPercent = 0.2,
            AveragePingMs = 18,
            JitterMs = 4
        };

    private static MtuTestResult BuildMtu() =>
        new()
        {
            CurrentMtu = 1500,
            RecommendedMtu = 1492,
            FragmentationDetected = true
        };

    private static CgnatDetectionResult BuildCgnat(bool enabled) =>
        new()
        {
            IsLikelyCgnat = enabled,
            Warnings = enabled ? ["CGNAT warning"] : []
        };

    private static IReadOnlyList<DnsBenchmarkResult> StableDnsResults() =>
    [
        new DnsBenchmarkResult
        {
            ProviderName = "Cloudflare",
            PrimaryDns = "1.1.1.1",
            SecondaryDns = "1.0.0.1",
            AverageResolveMs = 13,
            SuccessRate = 98,
            ConsistencyScore = 84,
            Score = 90
        },
        new DnsBenchmarkResult
        {
            ProviderName = "Google",
            PrimaryDns = "8.8.8.8",
            SecondaryDns = "8.8.4.4",
            AverageResolveMs = 19,
            SuccessRate = 96,
            ConsistencyScore = 71,
            Score = 82
        }
    ];

    private static IReadOnlyList<DnsBenchmarkResult> UnstableDnsResults() =>
    [
        new DnsBenchmarkResult
        {
            ProviderName = "Cloudflare",
            PrimaryDns = "1.1.1.1",
            SecondaryDns = "1.0.0.1",
            AverageResolveMs = 21,
            SuccessRate = 75,
            ConsistencyScore = 30,
            Score = 52
        }
    ];
}
