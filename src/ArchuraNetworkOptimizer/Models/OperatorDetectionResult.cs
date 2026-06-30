namespace ArchuraNetworkOptimizer.Models;

public sealed class OperatorDetectionResult
{
    public string DetectedOperatorName { get; set; } = "Unknown";
    public string Asn { get; set; } = "Unknown";
    public string PublicIp { get; set; } = "Unknown";
    public string WanIp { get; set; } = "Unknown";
    public bool IsLikelyCgnat { get; set; }
    public string ConnectionTypeGuess { get; set; } = "Unknown";
    public double ConfidenceScore { get; set; }
    public IReadOnlyList<string> DetectionMethods { get; set; } = Array.Empty<string>();
    public IReadOnlyList<string> Warnings { get; set; } = Array.Empty<string>();
}
