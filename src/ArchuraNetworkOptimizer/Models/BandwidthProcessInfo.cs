namespace ArchuraNetworkOptimizer.Models;

public sealed class BandwidthProcessInfo
{
    public string ProcessName { get; set; } = string.Empty;
    public int Pid { get; set; }
    public string Path { get; set; } = string.Empty;
    public double EstimatedDownloadBytesPerSec { get; set; }
    public double EstimatedUploadBytesPerSec { get; set; }
    public int ConnectionCount { get; set; }
    public IReadOnlyList<string> RemoteEndpoints { get; set; } = Array.Empty<string>();
}
