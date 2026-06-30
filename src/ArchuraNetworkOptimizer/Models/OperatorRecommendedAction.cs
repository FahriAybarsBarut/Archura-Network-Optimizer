namespace ArchuraNetworkOptimizer.Models;

public sealed class OperatorRecommendedAction
{
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public RecommendationImpact Impact { get; set; } = RecommendationImpact.Low;
    public RiskLevel Risk { get; set; } = RiskLevel.Low;
    public bool Reversible { get; set; } = true;
    public bool RequiresAdmin { get; set; }
    public IReadOnlyList<string> Steps { get; set; } = Array.Empty<string>();
    public IReadOnlyList<string> RollbackSteps { get; set; } = Array.Empty<string>();
}
