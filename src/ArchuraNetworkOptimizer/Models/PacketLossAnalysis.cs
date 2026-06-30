namespace ArchuraNetworkOptimizer.Models;

public sealed class PacketLossAnalysis
{
    public double GatewayPacketLossPercent { get; set; }
    public double DnsPacketLossPercent { get; set; }
    public double ExternalPacketLossPercent { get; set; }
    public IReadOnlyList<string> ServiceSpecificLossNotes { get; set; } = Array.Empty<string>();
}
