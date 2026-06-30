namespace ArchuraNetworkOptimizer.Settings;

public sealed class AppSettings
{
    public string SelectedOperatorProfile { get; set; } = "auto";
    public string SelectedInfrastructureType { get; set; } = "Auto";
    public bool AutoDetectOperator { get; set; } = true;
    public string LastOperatorDetectionResult { get; set; } = string.Empty;
    public string LastCgnatCheckResult { get; set; } = string.Empty;
    public string OperatorProfilesLastUpdated { get; set; } = string.Empty;
    public bool EnableOperatorBasedRecommendations { get; set; } = true;
}
