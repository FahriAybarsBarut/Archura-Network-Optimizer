namespace ArchuraNetworkOptimizer.Models;

public sealed class ProfileApplicationRecord
{
    public DateTimeOffset AppliedAt { get; set; } = DateTimeOffset.UtcNow;
    public string ProfileName { get; set; } = string.Empty;
    public bool DryRun { get; set; }
    public IReadOnlyList<string> Commands { get; set; } = Array.Empty<string>();
}
