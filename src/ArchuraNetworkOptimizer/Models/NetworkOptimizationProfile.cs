namespace ArchuraNetworkOptimizer.Models;

public sealed class NetworkOptimizationProfile
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Mode { get; set; } = string.Empty;
    public IReadOnlyList<NetworkChangePlan> Changes { get; set; } = Array.Empty<NetworkChangePlan>();
    public RiskLevel RiskLevel { get; set; } = RiskLevel.Low;
    public bool RequiresRestart { get; set; }
    public bool RequiresAdmin { get; set; }
    public IReadOnlyList<string> RollbackSteps { get; set; } = Array.Empty<string>();
}
