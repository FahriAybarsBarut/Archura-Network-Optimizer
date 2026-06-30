namespace ArchuraNetworkOptimizer.Models;

public sealed class NetworkChangePlan
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public IReadOnlyList<string> Commands { get; set; } = Array.Empty<string>();
    public IReadOnlyDictionary<string, string> RegistryChanges { get; set; } = new Dictionary<string, string>();
    public IReadOnlyList<string> FilesTouched { get; set; } = Array.Empty<string>();
    public IReadOnlyList<string> ServicesAffected { get; set; } = Array.Empty<string>();
    public IReadOnlyList<string> RollbackCommands { get; set; } = Array.Empty<string>();
    public bool RequiresReboot { get; set; }
}
