namespace ArchuraNetworkOptimizer.Models;

public sealed class GameServerTestResult
{
    public string ProfileName { get; set; } = string.Empty;
    public string Host { get; set; } = string.Empty;
    public bool UsedTcpFallback { get; set; }
    public NetworkTestStatistics PingStats { get; set; } = new();
    public double TcpLatencyMs { get; set; }
    public double DnsResolutionMs { get; set; }
    public string? TracerouteOutput { get; set; }
}
