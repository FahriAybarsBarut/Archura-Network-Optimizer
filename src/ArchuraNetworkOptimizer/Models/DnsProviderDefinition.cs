namespace ArchuraNetworkOptimizer.Models;

public sealed class DnsProviderDefinition
{
    public string ProviderName { get; set; } = string.Empty;
    public string PrimaryDns { get; set; } = string.Empty;
    public string SecondaryDns { get; set; } = string.Empty;
    public bool DohSupported { get; set; }
}
