namespace ArchuraNetworkOptimizer.Models;

public sealed class TcpOptimizationReport
{
    public IReadOnlyDictionary<string, string> RawSettings { get; set; } = new Dictionary<string, string>();
    public IReadOnlyList<string> Notes { get; set; } = Array.Empty<string>();
    public IReadOnlyList<string> UnsupportedSettings { get; set; } = Array.Empty<string>();
}
