using ArchuraNetworkOptimizer.Services;
using ArchuraNetworkOptimizer.Tests.TestDoubles;

namespace ArchuraNetworkOptimizer.Tests;

public sealed class OperatorDetectionMappingTests
{
    [Theory]
    [InlineData("AS9121", "Turk Telekom", "Turk Telekom")]
    [InlineData("AS34984", "TurkNet Iletisim", "TurkNet")]
    [InlineData("AS12735", "Turkcell Superonline", "Superonline")]
    [InlineData("AS15924", "Vodafone Net Iletisim", "Vodafone")]
    public void MapsKnownOperatorKeywords(string asn, string org, string expected)
    {
        var service = BuildService();

        var mapped = service.MapOperatorFromAsnOrOrg(asn, org);

        Assert.Equal(expected, mapped);
    }

    [Fact]
    public void ReturnsUnknownWhenNoKeywordMatches()
    {
        var service = BuildService();

        var mapped = service.MapOperatorFromAsnOrOrg("AS0000", "Random Provider");

        Assert.Equal("Unknown", mapped);
    }

    private static OperatorDetectionService BuildService()
    {
        var diagnostics = new NetworkDiagnosticsService(new FakeCommandExecutor());
        var cgnat = new CgnatDetectionService();
        return new OperatorDetectionService(diagnostics, cgnat);
    }
}
