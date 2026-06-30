namespace ArchuraNetworkOptimizer.Models;

public sealed class CgnatDetectionResult
{
    public string PublicIp { get; set; } = "Unknown";
    public string WanIp { get; set; } = "Unknown";
    public bool IsLikelyCgnat { get; set; }
    public bool IsWanPrivateOrSharedAddress { get; set; }
    public string MatchedAddressRange { get; set; } = string.Empty;
    public IReadOnlyList<string> Warnings { get; set; } = Array.Empty<string>();
    public string Summary { get; set; } = string.Empty;
}
