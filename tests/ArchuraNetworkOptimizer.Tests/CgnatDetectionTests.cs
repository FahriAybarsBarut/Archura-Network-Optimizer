using ArchuraNetworkOptimizer.Services;

namespace ArchuraNetworkOptimizer.Tests;

public sealed class CgnatDetectionTests
{
    private readonly CgnatDetectionService _service = new();

    [Fact]
    public void DetectsCgnatWhenWanIpInSharedRange()
    {
        var result = _service.Detect("95.10.20.30", "100.76.5.4");

        Assert.True(result.IsLikelyCgnat);
        Assert.True(result.IsWanPrivateOrSharedAddress);
        Assert.Equal("100.64.0.0/10", result.MatchedAddressRange);
    }

    [Fact]
    public void DetectsNoStrongCgnatSignalWhenIpsMatchAndPublic()
    {
        var result = _service.Detect("95.10.20.30", "95.10.20.30");

        Assert.False(result.IsLikelyCgnat);
    }

    [Fact]
    public void AddsManualWanIpWarningWhenWanMissing()
    {
        var result = _service.Detect("95.10.20.30", "Unknown");

        Assert.Contains(result.Warnings, w => w.Contains("WAN IP", StringComparison.OrdinalIgnoreCase));
    }
}
