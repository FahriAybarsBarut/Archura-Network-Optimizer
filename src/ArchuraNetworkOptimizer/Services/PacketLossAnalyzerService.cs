using ArchuraNetworkOptimizer.Models;

namespace ArchuraNetworkOptimizer.Services;

public sealed class PacketLossAnalyzerService(NetworkDiagnosticsService diagnosticsService)
{
    private readonly NetworkDiagnosticsService _diagnosticsService = diagnosticsService;

    public async Task<(PacketLossAnalysis Analysis, IReadOnlyList<string> Insights)> AnalyzeAsync(
        string dnsTarget = "1.1.1.1",
        IReadOnlyList<string>? externalTargets = null,
        CancellationToken cancellationToken = default)
    {
        externalTargets ??= ["1.1.1.1", "8.8.8.8", "9.9.9.9"];
        var snapshot = _diagnosticsService.GetActiveNetworkSnapshot();

        var gatewayLoss = 0.0;
        if (!string.Equals(snapshot.Gateway, "Unknown", StringComparison.OrdinalIgnoreCase))
        {
            var gatewayStats = await _diagnosticsService.RunPingTestAsync(snapshot.Gateway, attempts: 30, cancellationToken: cancellationToken)
                .ConfigureAwait(false);
            gatewayLoss = gatewayStats.PacketLossPercent;
        }

        var dnsStats = await _diagnosticsService.RunPingTestAsync(dnsTarget, attempts: 30, cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        var externalLossSamples = new List<double>();
        foreach (var target in externalTargets)
        {
            var stats = await _diagnosticsService.RunPingTestAsync(target, attempts: 30, cancellationToken: cancellationToken)
                .ConfigureAwait(false);
            externalLossSamples.Add(stats.PacketLossPercent);
        }

        var analysis = new PacketLossAnalysis
        {
            GatewayPacketLossPercent = gatewayLoss,
            DnsPacketLossPercent = dnsStats.PacketLossPercent,
            ExternalPacketLossPercent = externalLossSamples.Count == 0 ? 0 : externalLossSamples.Average()
        };

        var insights = new List<string>();
        if (analysis.GatewayPacketLossPercent > 0.5)
        {
            insights.Add("Gateway'e kadar kayip var: yerel ag/Wi-Fi/router problemi olasi.");
        }
        else if (analysis.ExternalPacketLossPercent > 0.5)
        {
            insights.Add("Gateway temiz, dis hedefte kayip var: ISP/routing kaynakli olabilir.");
        }
        else
        {
            insights.Add("Belirgin paket kaybi problemi gorunmedi.");
        }

        return (analysis, insights);
    }
}
