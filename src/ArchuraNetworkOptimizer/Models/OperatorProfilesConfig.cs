namespace ArchuraNetworkOptimizer.Models;

public sealed class OperatorProfilesConfig
{
    public string Version { get; set; } = "1.0.0";
    public string Country { get; set; } = "TR";
    public string LastUpdated { get; set; } = DateTime.UtcNow.ToString("yyyy-MM-dd");
    public string Disclaimer { get; set; } = string.Empty;
    public IReadOnlyList<OperatorProfile> Profiles { get; set; } = Array.Empty<OperatorProfile>();
}
