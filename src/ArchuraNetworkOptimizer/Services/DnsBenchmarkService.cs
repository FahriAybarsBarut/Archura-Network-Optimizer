using ArchuraNetworkOptimizer.Models;
using ArchuraNetworkOptimizer.Utilities;

namespace ArchuraNetworkOptimizer.Services;

public sealed class DnsBenchmarkService(ICommandExecutor commandExecutor)
{
    private static readonly string[] DefaultDomains =
    {
        "discord.com",
        "google.com",
        "cloudflare.com",
        "microsoft.com",
        "steamcdn-a.akamaihd.net",
        "epicgames.com",
        "riotgames.com",
        "roblox.com"
    };

    private readonly ICommandExecutor _commandExecutor = commandExecutor;

    public IReadOnlyList<DnsProviderDefinition> GetDefaultProviders() =>
        new[]
        {
            new DnsProviderDefinition { ProviderName = "Cloudflare", PrimaryDns = "1.1.1.1", SecondaryDns = "1.0.0.1", DohSupported = true },
            new DnsProviderDefinition { ProviderName = "Google", PrimaryDns = "8.8.8.8", SecondaryDns = "8.8.4.4", DohSupported = true },
            new DnsProviderDefinition { ProviderName = "Quad9", PrimaryDns = "9.9.9.9", SecondaryDns = "149.112.112.112", DohSupported = true },
            new DnsProviderDefinition { ProviderName = "OpenDNS", PrimaryDns = "208.67.222.222", SecondaryDns = "208.67.220.220", DohSupported = true },
            new DnsProviderDefinition { ProviderName = "AdGuard DNS", PrimaryDns = "94.140.14.14", SecondaryDns = "94.140.15.15", DohSupported = true }
        };

    public async Task<IReadOnlyList<DnsBenchmarkResult>> RunBenchmarkAsync(
        IEnumerable<DnsProviderDefinition>? providers = null,
        IEnumerable<string>? domains = null,
        bool dryRun = false,
        CancellationToken cancellationToken = default)
    {
        var selectedProviders = providers?.ToArray() ?? GetDefaultProviders().ToArray();
        var selectedDomains = domains?.ToArray() ?? DefaultDomains;

        var results = new List<DnsBenchmarkResult>();

        foreach (var provider in selectedProviders)
        {
            var latencies = new List<double>();
            var failed = 0;

            foreach (var domain in selectedDomains)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var command = $"Resolve-DnsName -Name '{domain}' -Server '{provider.PrimaryDns}' -DnsOnly -QuickTimeout -ErrorAction Stop | Out-Null";
                var startedAt = DateTime.UtcNow;
                var execution = await _commandExecutor.ExecuteAsync(command, dryRun, cancellationToken).ConfigureAwait(false);
                var elapsed = (DateTime.UtcNow - startedAt).TotalMilliseconds;

                if (!dryRun && execution.ExitCode != 0)
                {
                    failed++;
                }
                else
                {
                    latencies.Add(elapsed);
                }
            }

            var sampleCount = selectedDomains.Length;
            var successRate = sampleCount == 0 ? 0 : ((sampleCount - failed) * 100.0 / sampleCount);
            var averageMs = StatisticsCalculator.Average(latencies);
            var consistency = CalculateConsistency(latencies);
            var score = CalculateScore(averageMs, successRate, consistency);

            results.Add(new DnsBenchmarkResult
            {
                ProviderName = provider.ProviderName,
                PrimaryDns = provider.PrimaryDns,
                SecondaryDns = provider.SecondaryDns,
                AverageResolveMs = averageMs,
                FailedQueries = failed,
                SuccessRate = successRate,
                DohSupported = provider.DohSupported,
                Score = score,
                ConsistencyScore = consistency,
                SampleResolveTimes = latencies.ToArray()
            });
        }

        var ordered = results
            .OrderByDescending(r => r.Score)
            .ThenByDescending(r => r.SuccessRate)
            .ThenBy(r => r.AverageResolveMs)
            .ToList();

        for (var i = 0; i < ordered.Count; i++)
        {
            ordered[i].RecommendedForGaming = i == 0 && ordered[i].SuccessRate >= 90 && ordered[i].ConsistencyScore >= 55;
            ordered[i].RecommendedForDownload = i <= 1 && ordered[i].SuccessRate >= 85 && ordered[i].ConsistencyScore >= 45;
        }

        return ordered;
    }

    public static bool IsStableEnoughForAutomaticSwitch(IReadOnlyList<DnsBenchmarkResult> results)
    {
        var best = results.OrderByDescending(r => r.Score).FirstOrDefault();
        if (best is null)
        {
            return false;
        }

        return best.SuccessRate >= 95 && best.ConsistencyScore >= 60;
    }

    private static double CalculateConsistency(IReadOnlyList<double> samples)
    {
        if (samples.Count <= 1)
        {
            return 0;
        }

        var avg = samples.Average();
        var variance = samples.Select(s => Math.Pow(s - avg, 2)).Average();
        var standardDeviation = Math.Sqrt(variance);
        return Math.Clamp(100 - (standardDeviation * 2.2), 0, 100);
    }

    private static double CalculateScore(double averageMs, double successRate, double consistencyScore)
    {
        var latencySubScore = Math.Clamp(100 - averageMs, 0, 100);
        return Math.Round((successRate * 0.6) + (latencySubScore * 0.25) + (consistencyScore * 0.15), 2);
    }
}
