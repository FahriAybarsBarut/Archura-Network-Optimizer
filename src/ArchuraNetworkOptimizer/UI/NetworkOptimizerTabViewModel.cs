using ArchuraNetworkOptimizer.Models;

namespace ArchuraNetworkOptimizer.UI;

public sealed class NetworkOptimizerTabViewModel
{
    public GeneralStatusCard GeneralStatus { get; set; } = new();
    public QuickActionsCard QuickActions { get; set; } = new();
    public TestActionsCard Tests { get; set; } = new();
    public BackgroundUsageCard BackgroundUsage { get; set; } = new();
    public RecommendationCard Recommendations { get; set; } = new();
    public OperatorProfileCard OperatorProfile { get; set; } = new();
}

public sealed class GeneralStatusCard
{
    public string ActiveAdapter { get; set; } = "Unknown";
    public string ConnectionType { get; set; } = "Unknown";
    public IReadOnlyList<string> DnsServers { get; set; } = Array.Empty<string>();
    public double AveragePing { get; set; }
    public double Jitter { get; set; }
    public double PacketLossPercent { get; set; }
    public int Mtu { get; set; }
    public int HealthScore { get; set; }
}

public sealed class QuickActionsCard
{
    public IReadOnlyList<string> Actions { get; set; } =
    [
        "Oyun icin optimize et",
        "Download/Upload icin optimize et",
        "Discord stabilite profili",
        "Varsayilana don",
        "Dry-run goster"
    ];
}

public sealed class TestActionsCard
{
    public IReadOnlyList<string> Actions { get; set; } =
    [
        "Ping/Jitter/Paket kaybi testi",
        "DNS benchmark",
        "MTU testi",
        "Bufferbloat testi",
        "Oyun profili testi"
    ];
}

public sealed class BackgroundUsageCard
{
    public IReadOnlyList<BandwidthProcessInfo> Processes { get; set; } = Array.Empty<BandwidthProcessInfo>();
}

public sealed class RecommendationCard
{
    public IReadOnlyList<OperatorRecommendedAction> Items { get; set; } = Array.Empty<OperatorRecommendedAction>();
}

public sealed class OperatorProfileCard
{
    public IReadOnlyList<string> OperatorOptions { get; set; } =
    [
        "Otomatik algila",
        "Turk Telekom VDSL",
        "Turk Telekom Fiber",
        "TurkNet VDSL",
        "TurkNet GigaFiber",
        "Superonline Fiber",
        "Vodafone Net",
        "Millenicom",
        "Netspeed",
        "Comnet",
        "Kablonet DOCSIS",
        "Turkcell Mobil",
        "Vodafone TR Mobil",
        "Turk Telekom Mobil",
        "Ozel / Bilmiyorum"
    ];

    public IReadOnlyList<string> InfrastructureOptions { get; set; } =
    [
        "Otomatik",
        "Fiber",
        "VDSL",
        "DOCSIS / Kablonet",
        "Mobil 4G",
        "Mobil 5G",
        "Bilmiyorum"
    ];
}
