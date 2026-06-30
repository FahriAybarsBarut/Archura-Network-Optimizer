using ArchuraNetworkOptimizer.Models;

namespace ArchuraNetworkOptimizer.Services;

public sealed class BufferbloatAnalyzerService(NetworkDiagnosticsService diagnosticsService)
{
    private readonly NetworkDiagnosticsService _diagnosticsService = diagnosticsService;

    public async Task<BufferbloatReport> AnalyzeAsync(
        string pingTarget = "1.1.1.1",
        Func<CancellationToken, Task>? downloadLoad = null,
        Func<CancellationToken, Task>? uploadLoad = null,
        CancellationToken cancellationToken = default)
    {
        var idle = await _diagnosticsService.RunPingTestAsync(pingTarget, attempts: 8, cancellationToken: cancellationToken).ConfigureAwait(false);

        if (downloadLoad is not null)
        {
            await downloadLoad(cancellationToken).ConfigureAwait(false);
        }

        var downloadPing = await _diagnosticsService.RunPingTestAsync(pingTarget, attempts: 8, cancellationToken: cancellationToken).ConfigureAwait(false);

        if (uploadLoad is not null)
        {
            await uploadLoad(cancellationToken).ConfigureAwait(false);
        }

        var uploadPing = await _diagnosticsService.RunPingTestAsync(pingTarget, attempts: 8, cancellationToken: cancellationToken).ConfigureAwait(false);
        return BuildReport(idle.AverageMs, downloadPing.AverageMs, uploadPing.AverageMs);
    }

    public BufferbloatReport BuildReport(double idlePingMs, double downloadLoadPingMs, double uploadLoadPingMs)
    {
        var downloadInflation = Math.Max(0, downloadLoadPingMs - idlePingMs);
        var uploadInflation = Math.Max(0, uploadLoadPingMs - idlePingMs);
        var score = (int)Math.Clamp(Math.Round((downloadInflation + uploadInflation) / 2), 0, 100);
        var suspected = score >= 25;

        var recommendations = new List<string>();
        if (suspected)
        {
            recommendations.Add("Bufferbloat supheleniliyor. Asil cozum router uzerinde SQM/CAKE/FQ-CoDel olabilir.");
            recommendations.Add("Upload hizini router QoS ile %85-%90 sinirlamak gecikmeyi azaltabilir.");
            recommendations.Add("Bu problem yalnizca Windows ayarlariyla tam olarak cozulmeyebilir.");
        }
        else
        {
            recommendations.Add("Belirgin bufferbloat bulgusu yok. Yine de yogun saatlerde tekrar test edin.");
        }

        return new BufferbloatReport
        {
            IdlePingMs = idlePingMs,
            DownloadLoadPingMs = downloadLoadPingMs,
            UploadLoadPingMs = uploadLoadPingMs,
            DownloadInflationMs = downloadInflation,
            UploadInflationMs = uploadInflation,
            Score = score,
            SuspectedBufferbloat = suspected,
            Recommendations = recommendations
        };
    }
}
