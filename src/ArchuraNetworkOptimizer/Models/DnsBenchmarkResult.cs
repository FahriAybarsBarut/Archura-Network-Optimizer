namespace ArchuraNetworkOptimizer.Models;

public sealed class DnsBenchmarkResult
{
    public string ProviderName { get; set; } = string.Empty;
    public string PrimaryDns { get; set; } = string.Empty;
    public string SecondaryDns { get; set; } = string.Empty;
    public double AverageResolveMs { get; set; }
    public int FailedQueries { get; set; }
    public double SuccessRate { get; set; }
    public bool DohSupported { get; set; }
    public double Score { get; set; }
    public bool RecommendedForGaming { get; set; }
    public bool RecommendedForDownload { get; set; }
    public double ConsistencyScore { get; set; }
    public IReadOnlyList<double> SampleResolveTimes { get; set; } = Array.Empty<double>();
}
