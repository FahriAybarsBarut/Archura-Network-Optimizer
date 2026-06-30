namespace ArchuraNetworkOptimizer.Models;

public sealed class MtuTestResult
{
    public string AdapterName { get; set; } = "Unknown";
    public int CurrentMtu { get; set; }
    public int RecommendedMtu { get; set; }
    public int PathMtu { get; set; }
    public bool FragmentationDetected { get; set; }
    public bool TunnelOrVpnDetected { get; set; }
    public IReadOnlyList<string> Notes { get; set; } = Array.Empty<string>();
}
