namespace ArchuraNetworkOptimizer.Models;

public sealed class NetworkHealthReport
{
    public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.UtcNow;
    public string ActiveAdapterName { get; set; } = "Unknown";
    public string ConnectionType { get; set; } = "Unknown";
    public string Gateway { get; set; } = "Unknown";
    public IReadOnlyList<string> DnsServers { get; set; } = Array.Empty<string>();
    public double AveragePingMs { get; set; }
    public double MinPingMs { get; set; }
    public double MaxPingMs { get; set; }
    public double JitterMs { get; set; }
    public double PacketLossPercent { get; set; }
    public double DnsAverageMs { get; set; }
    public int Mtu { get; set; }
    public int? RecommendedMtu { get; set; }
    public bool ProxyEnabled { get; set; }
    public bool SuspectedVpnOrTunnel { get; set; }
    public bool Ipv4Enabled { get; set; }
    public bool Ipv6Enabled { get; set; }
    public string WindowsTcpSummary { get; set; } = string.Empty;
    public string ActiveProxyStatus { get; set; } = "Unknown";
    public IReadOnlyList<string> ActiveNetworkServices { get; set; } = Array.Empty<string>();
    public int BufferbloatScore { get; set; }
    public bool BufferbloatSuspected { get; set; }
    public int HealthScore { get; set; }
    public IReadOnlyList<string> Recommendations { get; set; } = Array.Empty<string>();
}
