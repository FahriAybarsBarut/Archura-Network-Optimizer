namespace ArchuraNetworkOptimizer.Models;

public sealed class GameServerTestProfile
{
    public string Name { get; set; } = string.Empty;
    public IReadOnlyList<string> Hosts { get; set; } = Array.Empty<string>();
    public int TcpFallbackPort { get; set; } = 443;
    public bool UseIcmpWhenAvailable { get; set; } = true;
    public bool EnableTraceroute { get; set; }
    public bool EnablePacketLossTest { get; set; } = true;
    public bool EnableJitterTest { get; set; } = true;
    public bool EnableDnsResolutionTest { get; set; } = true;
}
