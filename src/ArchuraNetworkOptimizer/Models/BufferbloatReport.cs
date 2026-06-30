namespace ArchuraNetworkOptimizer.Models;

public sealed class BufferbloatReport
{
    public double IdlePingMs { get; set; }
    public double DownloadLoadPingMs { get; set; }
    public double UploadLoadPingMs { get; set; }
    public double DownloadInflationMs { get; set; }
    public double UploadInflationMs { get; set; }
    public int Score { get; set; }
    public bool SuspectedBufferbloat { get; set; }
    public IReadOnlyList<string> Recommendations { get; set; } = Array.Empty<string>();
}
