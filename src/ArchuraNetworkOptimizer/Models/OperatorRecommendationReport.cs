namespace ArchuraNetworkOptimizer.Models;

public sealed class OperatorRecommendationReport
{
    public string SelectedOperatorProfile { get; set; } = string.Empty;
    public NetworkGoal Goal { get; set; } = NetworkGoal.Balanced;
    public string Summary { get; set; } = string.Empty;
    public string RecommendedDns { get; set; } = string.Empty;
    public string RecommendedMtuAction { get; set; } = string.Empty;
    public string RecommendedTcpProfile { get; set; } = string.Empty;
    public string RecommendedDpiMode { get; set; } = string.Empty;
    public string CgnatWarning { get; set; } = string.Empty;
    public string BufferbloatWarning { get; set; } = string.Empty;
    public string WifiWarning { get; set; } = string.Empty;
    public IReadOnlyList<string> GameSpecificNotes { get; set; } = Array.Empty<string>();
    public IReadOnlyList<string> DownloadSpecificNotes { get; set; } = Array.Empty<string>();
    public IReadOnlyList<OperatorRecommendedAction> Actions { get; set; } = Array.Empty<OperatorRecommendedAction>();
    public IReadOnlyList<string> RollbackPlan { get; set; } = Array.Empty<string>();
}
