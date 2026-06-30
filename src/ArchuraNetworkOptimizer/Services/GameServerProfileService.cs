using ArchuraNetworkOptimizer.Models;

namespace ArchuraNetworkOptimizer.Services;

public sealed class GameServerProfileService(NetworkDiagnosticsService diagnosticsService)
{
    private readonly NetworkDiagnosticsService _diagnosticsService = diagnosticsService;

    public IReadOnlyList<GameServerTestProfile> GetBuiltInProfiles() =>
    [
        new GameServerTestProfile { Name = "Discord voice", Hosts = ["discord.com"], TcpFallbackPort = 443, EnableTraceroute = true },
        new GameServerTestProfile { Name = "Steam", Hosts = ["store.steampowered.com", "steamcdn-a.akamaihd.net"], TcpFallbackPort = 443 },
        new GameServerTestProfile { Name = "Epic Games", Hosts = ["epicgames.com"], TcpFallbackPort = 443 },
        new GameServerTestProfile { Name = "Riot Games", Hosts = ["riotgames.com"], TcpFallbackPort = 443 },
        new GameServerTestProfile { Name = "Valorant", Hosts = ["playvalorant.com"], TcpFallbackPort = 443 },
        new GameServerTestProfile { Name = "League of Legends", Hosts = ["leagueoflegends.com"], TcpFallbackPort = 443 },
        new GameServerTestProfile { Name = "Roblox", Hosts = ["roblox.com"], TcpFallbackPort = 443 },
        new GameServerTestProfile { Name = "Minecraft", Hosts = ["api.minecraftservices.com"], TcpFallbackPort = 443 }
    ];

    public async Task<IReadOnlyList<GameServerTestResult>> RunProfileAsync(
        GameServerTestProfile profile,
        CancellationToken cancellationToken = default)
    {
        var results = new List<GameServerTestResult>();

        foreach (var host in profile.Hosts)
        {
            var ping = await _diagnosticsService.RunPingTestAsync(host, attempts: 8, cancellationToken: cancellationToken).ConfigureAwait(false);
            var usedTcpFallback = ping.SuccessCount == 0;
            var tcpLatency = usedTcpFallback
                ? await _diagnosticsService.RunTcpConnectLatencyTestAsync(host, profile.TcpFallbackPort, cancellationToken: cancellationToken).ConfigureAwait(false)
                : 0;
            var dnsLatency = profile.EnableDnsResolutionTest
                ? await _diagnosticsService.RunDnsResolveTestAsync(host, cancellationToken: cancellationToken).ConfigureAwait(false)
                : 0;

            string? traceroute = null;
            if (profile.EnableTraceroute)
            {
                traceroute = await _diagnosticsService.RunTracerouteAsync(host, cancellationToken: cancellationToken).ConfigureAwait(false);
            }

            results.Add(new GameServerTestResult
            {
                ProfileName = profile.Name,
                Host = host,
                UsedTcpFallback = usedTcpFallback,
                PingStats = ping,
                TcpLatencyMs = tcpLatency,
                DnsResolutionMs = dnsLatency,
                TracerouteOutput = traceroute
            });
        }

        return results;
    }
}
