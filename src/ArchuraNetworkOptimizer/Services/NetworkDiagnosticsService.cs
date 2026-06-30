using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using ArchuraNetworkOptimizer.Models;
using ArchuraNetworkOptimizer.Utilities;

namespace ArchuraNetworkOptimizer.Services;

public sealed class NetworkDiagnosticsService(ICommandExecutor commandExecutor)
{
    private static readonly string[] TunnelKeywords =
    {
        "vpn", "wireguard", "openvpn", "tun", "tap", "clash", "v2ray", "outline", "proton"
    };

    private readonly ICommandExecutor _commandExecutor = commandExecutor;

    public async Task<NetworkTestStatistics> RunPingTestAsync(
        string target,
        int attempts = 10,
        int timeoutMs = 1200,
        CancellationToken cancellationToken = default)
    {
        using var ping = new Ping();
        var samples = new List<double>();
        var success = 0;

        for (var i = 0; i < attempts; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                var reply = await ping.SendPingAsync(target, timeoutMs).ConfigureAwait(false);
                if (reply.Status == IPStatus.Success)
                {
                    success++;
                    samples.Add(reply.RoundtripTime);
                }
            }
            catch
            {
                // Ignore transient resolution/ping failures.
            }
        }

        return new NetworkTestStatistics
        {
            Target = target,
            AttemptCount = attempts,
            SuccessCount = success,
            SamplesMs = samples,
            AverageMs = StatisticsCalculator.Average(samples),
            MinMs = StatisticsCalculator.Min(samples),
            MaxMs = StatisticsCalculator.Max(samples),
            JitterMs = StatisticsCalculator.Jitter(samples),
            PacketLossPercent = attempts == 0 ? 0 : ((attempts - success) * 100.0 / attempts)
        };
    }

    public async Task<double> RunTcpConnectLatencyTestAsync(
        string host,
        int port,
        int attempts = 5,
        int timeoutMs = 1800,
        CancellationToken cancellationToken = default)
    {
        var samples = new List<double>();

        for (var i = 0; i < attempts; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var startedAt = DateTime.UtcNow;
            using var tcpClient = new TcpClient();

            try
            {
                var connectTask = tcpClient.ConnectAsync(host, port, cancellationToken).AsTask();
                var completed = await Task.WhenAny(connectTask, Task.Delay(timeoutMs, cancellationToken)).ConfigureAwait(false);
                if (completed == connectTask && tcpClient.Connected)
                {
                    samples.Add((DateTime.UtcNow - startedAt).TotalMilliseconds);
                }
            }
            catch
            {
                // Ignore failed samples; success rate is handled by empty results.
            }
        }

        return StatisticsCalculator.Average(samples);
    }

    public async Task<double> RunDnsResolveTestAsync(
        string domain,
        int attempts = 5,
        CancellationToken cancellationToken = default)
    {
        var samples = new List<double>();

        for (var i = 0; i < attempts; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var startedAt = DateTime.UtcNow;
            try
            {
                var addresses = await Dns.GetHostAddressesAsync(domain, cancellationToken).ConfigureAwait(false);
                if (addresses.Length > 0)
                {
                    samples.Add((DateTime.UtcNow - startedAt).TotalMilliseconds);
                }
            }
            catch
            {
                // Ignore failed sample.
            }
        }

        return StatisticsCalculator.Average(samples);
    }

    public (string AdapterName, string ConnectionType, string Gateway, IReadOnlyList<string> DnsServers, int Mtu, bool Ipv4Enabled, bool Ipv6Enabled)
        GetActiveNetworkSnapshot()
    {
        var active = NetworkInterface.GetAllNetworkInterfaces()
            .Where(n => n.OperationalStatus == OperationalStatus.Up)
            .Where(n => n.NetworkInterfaceType != NetworkInterfaceType.Loopback)
            .Select(n => new { Interface = n, Props = n.GetIPProperties() })
            .Where(n => n.Props.GatewayAddresses.Any(g => g.Address.AddressFamily == AddressFamily.InterNetwork))
            .OrderByDescending(n => n.Interface.Speed)
            .FirstOrDefault();

        if (active is null)
        {
            return ("Unknown", "Unknown", "Unknown", Array.Empty<string>(), 0, false, false);
        }

        var gateway = active.Props.GatewayAddresses
            .FirstOrDefault(g => g.Address.AddressFamily == AddressFamily.InterNetwork)?
            .Address
            .ToString() ?? "Unknown";

        var dnsServers = active.Props.DnsAddresses
            .Where(d => d.AddressFamily == AddressFamily.InterNetwork)
            .Select(d => d.ToString())
            .Distinct()
            .ToArray();

        var mtu = active.Interface.GetIPProperties().GetIPv4Properties()?.Mtu ?? 0;
        var connectionType = active.Interface.NetworkInterfaceType.ToString();
        var ipv4Enabled = active.Props.UnicastAddresses.Any(a => a.Address.AddressFamily == AddressFamily.InterNetwork);
        var ipv6Enabled = active.Props.UnicastAddresses.Any(a => a.Address.AddressFamily == AddressFamily.InterNetworkV6);

        return (active.Interface.Name, connectionType, gateway, dnsServers, mtu, ipv4Enabled, ipv6Enabled);
    }

    public async Task<(bool Enabled, string Status)> GetProxyStatusAsync(CancellationToken cancellationToken = default)
    {
        var result = await _commandExecutor.ExecuteAsync("netsh winhttp show proxy", cancellationToken: cancellationToken).ConfigureAwait(false);
        var output = string.Join(Environment.NewLine, new[] { result.StandardOutput, result.StandardError });

        var enabled = !output.Contains("Direct access", StringComparison.OrdinalIgnoreCase);
        return (enabled, output.Trim());
    }

    public IReadOnlyList<string> DetectActiveTunnelOrProxyProcesses()
    {
        try
        {
            return System.Diagnostics.Process.GetProcesses()
                .Select(p => p.ProcessName)
                .Where(name => TunnelKeywords.Any(k => name.Contains(k, StringComparison.OrdinalIgnoreCase)))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }
        catch
        {
            return Array.Empty<string>();
        }
    }

    public async Task<string> GetTcpGlobalSummaryAsync(CancellationToken cancellationToken = default)
    {
        var result = await _commandExecutor.ExecuteAsync("netsh int tcp show global", cancellationToken: cancellationToken).ConfigureAwait(false);
        return string.IsNullOrWhiteSpace(result.StandardOutput) ? result.StandardError : result.StandardOutput;
    }

    public async Task<string> RunTracerouteAsync(string target, bool dryRun = false, CancellationToken cancellationToken = default)
    {
        var result = await _commandExecutor.ExecuteAsync($"tracert -d {target}", dryRun, cancellationToken).ConfigureAwait(false);
        return string.IsNullOrWhiteSpace(result.StandardOutput) ? result.StandardError : result.StandardOutput;
    }

    public async Task<NetworkHealthReport> RunQuickHealthCheckAsync(
        string pingTarget = "1.1.1.1",
        string dnsDomain = "cloudflare.com",
        CancellationToken cancellationToken = default)
    {
        var pingStats = await RunPingTestAsync(pingTarget, cancellationToken: cancellationToken).ConfigureAwait(false);
        var dnsLatency = await RunDnsResolveTestAsync(dnsDomain, cancellationToken: cancellationToken).ConfigureAwait(false);
        var snapshot = GetActiveNetworkSnapshot();
        var proxy = await GetProxyStatusAsync(cancellationToken).ConfigureAwait(false);
        var tcpSummary = await GetTcpGlobalSummaryAsync(cancellationToken).ConfigureAwait(false);
        var activeServices = DetectActiveTunnelOrProxyProcesses();

        var recs = new List<string>();
        if (pingStats.JitterMs > 20)
        {
            recs.Add("Yuksek jitter tespit edildi. Oyun icin Ethernet ve split tunneling onerilir.");
        }

        if (pingStats.PacketLossPercent > 1)
        {
            recs.Add("Paket kaybi var. Gateway ve dis hedef testleriyle yerel/ISP ayrimi yapin.");
        }

        if (proxy.Enabled)
        {
            recs.Add("Aktif proxy gorunuyor. Gereksizse oyun profili oncesi kapatma onerilir.");
        }

        if (activeServices.Count > 0)
        {
            recs.Add("VPN/tunel/proxy servisleri algilandi. Zincirlenmis tuneller gecikmeyi artirabilir.");
        }

        var score = ComputeHealthScore(pingStats, dnsLatency, proxy.Enabled);

        return new NetworkHealthReport
        {
            Timestamp = DateTimeOffset.UtcNow,
            ActiveAdapterName = snapshot.AdapterName,
            ConnectionType = snapshot.ConnectionType,
            Gateway = snapshot.Gateway,
            DnsServers = snapshot.DnsServers,
            AveragePingMs = pingStats.AverageMs,
            MinPingMs = pingStats.MinMs,
            MaxPingMs = pingStats.MaxMs,
            JitterMs = pingStats.JitterMs,
            PacketLossPercent = pingStats.PacketLossPercent,
            DnsAverageMs = dnsLatency,
            Mtu = snapshot.Mtu,
            ProxyEnabled = proxy.Enabled,
            SuspectedVpnOrTunnel = activeServices.Count > 0,
            Ipv4Enabled = snapshot.Ipv4Enabled,
            Ipv6Enabled = snapshot.Ipv6Enabled,
            WindowsTcpSummary = tcpSummary,
            ActiveProxyStatus = proxy.Status,
            ActiveNetworkServices = activeServices,
            BufferbloatScore = 0,
            BufferbloatSuspected = false,
            HealthScore = score,
            Recommendations = recs
        };
    }

    private static int ComputeHealthScore(NetworkTestStatistics pingStats, double dnsLatency, bool proxyEnabled)
    {
        var score = 100.0;
        score -= Math.Min(35, pingStats.PacketLossPercent * 4);
        score -= Math.Min(25, pingStats.JitterMs);
        score -= Math.Min(20, pingStats.AverageMs / 5);
        score -= Math.Min(10, dnsLatency / 8);

        if (proxyEnabled)
        {
            score -= 5;
        }

        return (int)Math.Clamp(Math.Round(score), 0, 100);
    }
}
