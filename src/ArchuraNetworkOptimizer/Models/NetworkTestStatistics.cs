namespace ArchuraNetworkOptimizer.Models;

public sealed class NetworkTestStatistics
{
    public string Target { get; set; } = string.Empty;
    public int AttemptCount { get; set; }
    public int SuccessCount { get; set; }
    public double AverageMs { get; set; }
    public double MinMs { get; set; }
    public double MaxMs { get; set; }
    public double JitterMs { get; set; }
    public double PacketLossPercent { get; set; }
    public IReadOnlyList<double> SamplesMs { get; set; } = Array.Empty<double>();
}
