namespace ArchuraNetworkOptimizer.Models;

public sealed class OperatorProfile
{
    public string Id { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public IReadOnlyList<OperatorCategory> Category { get; set; } = Array.Empty<OperatorCategory>();
    public IReadOnlyList<string> DefaultDnsCandidates { get; set; } = Array.Empty<string>();
    public IReadOnlyList<string> AlternativeDnsCandidates { get; set; } = Array.Empty<string>();
    public DohPreference DohPreference { get; set; } = DohPreference.TestFirst;
    public Ipv6Recommendation Ipv6Recommendation { get; set; } = Ipv6Recommendation.TestFirst;
    public MtuStrategy MtuStrategy { get; set; } = MtuStrategy.TestAndSuggest;
    public IReadOnlyList<string> CommonIssues { get; set; } = Array.Empty<string>();
    public IReadOnlyList<string> GamingNotes { get; set; } = Array.Empty<string>();
    public IReadOnlyList<string> DownloadNotes { get; set; } = Array.Empty<string>();
    public IReadOnlyList<string> DpiBypassNotes { get; set; } = Array.Empty<string>();
    public IReadOnlyList<string> CgnatNotes { get; set; } = Array.Empty<string>();
    public IReadOnlyList<string> SuggestedTests { get; set; } = Array.Empty<string>();
    public RiskLevel RiskLevel { get; set; } = RiskLevel.Low;
    public DateOnly LastUpdated { get; set; } = DateOnly.FromDateTime(DateTime.UtcNow.Date);
    public string SourceNotes { get; set; } = string.Empty;
}
