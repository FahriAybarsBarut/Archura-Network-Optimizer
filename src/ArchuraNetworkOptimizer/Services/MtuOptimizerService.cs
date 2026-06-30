using System.Net.NetworkInformation;
using ArchuraNetworkOptimizer.Models;
using ArchuraNetworkOptimizer.Utilities;

namespace ArchuraNetworkOptimizer.Services;

public sealed class MtuOptimizerService(
    NetworkDiagnosticsService diagnosticsService,
    ICommandExecutor commandExecutor)
{
    private readonly NetworkDiagnosticsService _diagnosticsService = diagnosticsService;
    private readonly ICommandExecutor _commandExecutor = commandExecutor;
    private readonly Dictionary<string, int> _rollbackMtuValues = new(StringComparer.OrdinalIgnoreCase);

    public int GetCurrentMtu(string adapterName)
    {
        var networkInterface = NetworkInterface.GetAllNetworkInterfaces()
            .FirstOrDefault(n => string.Equals(n.Name, adapterName, StringComparison.OrdinalIgnoreCase));

        return networkInterface?.GetIPProperties().GetIPv4Properties()?.Mtu ?? 0;
    }

    public async Task<MtuTestResult> RunPathMtuDiscoveryAsync(
        string target = "1.1.1.1",
        CancellationToken cancellationToken = default)
    {
        var snapshot = _diagnosticsService.GetActiveNetworkSnapshot();
        var currentMtu = snapshot.Mtu;
        var pathMtu = await DiscoverPathMtuAsync(target, cancellationToken).ConfigureAwait(false);
        var recommended = pathMtu > 0 ? pathMtu : currentMtu;
        var tunnelDetected = _diagnosticsService.DetectActiveTunnelOrProxyProcesses().Count > 0;

        var notes = new List<string>();
        if (pathMtu > 0 && currentMtu > 0 && pathMtu < currentMtu)
        {
            notes.Add("Path MTU mevcut MTU degerinden dusuk gorunuyor. Parcalanma riski olabilir.");
        }

        if (tunnelDetected)
        {
            notes.Add("Aktif tunel/VPN servisleri algilandi. Ayrica tunel MTU testi yapilmasi onerilir.");
        }

        notes.Add("MTU degerleri otomatik olarak degistirilmez; once kullanici onayi gerekir.");

        return new MtuTestResult
        {
            AdapterName = snapshot.AdapterName,
            CurrentMtu = currentMtu,
            PathMtu = pathMtu,
            RecommendedMtu = recommended,
            FragmentationDetected = pathMtu > 0 && currentMtu > 0 && pathMtu < currentMtu,
            TunnelOrVpnDetected = tunnelDetected,
            Notes = notes
        };
    }

    public NetworkChangePlan BuildMtuChangePlan(string adapterName, int newMtu)
    {
        var currentMtu = GetCurrentMtu(adapterName);
        var command = $"netsh interface ipv4 set subinterface \"{adapterName}\" mtu={newMtu} store=persistent";
        var rollback = currentMtu > 0
            ? $"netsh interface ipv4 set subinterface \"{adapterName}\" mtu={currentMtu} store=persistent"
            : $"netsh interface ipv4 set subinterface \"{adapterName}\" mtu=1500 store=persistent";

        return new NetworkChangePlan
        {
            Title = $"MTU degisikligi: {adapterName}",
            Description = "Path MTU testine gore onerilen MTU degeri uygulanir.",
            Commands = new[] { command },
            RollbackCommands = new[] { rollback },
            FilesTouched = Array.Empty<string>(),
            ServicesAffected = Array.Empty<string>(),
            RequiresReboot = false
        };
    }

    public async Task<CommandExecutionResult> ApplyMtuAsync(
        string adapterName,
        int newMtu,
        bool dryRun = false,
        CancellationToken cancellationToken = default)
    {
        var current = GetCurrentMtu(adapterName);
        if (!_rollbackMtuValues.ContainsKey(adapterName) && current > 0)
        {
            _rollbackMtuValues[adapterName] = current;
        }

        var command = $"netsh interface ipv4 set subinterface \"{adapterName}\" mtu={newMtu} store=persistent";
        return await _commandExecutor.ExecuteAsync(command, dryRun, cancellationToken).ConfigureAwait(false);
    }

    public async Task<CommandExecutionResult> RollbackMtuAsync(
        string adapterName,
        bool dryRun = false,
        CancellationToken cancellationToken = default)
    {
        var rollbackValue = _rollbackMtuValues.TryGetValue(adapterName, out var stored) ? stored : 1500;
        var command = $"netsh interface ipv4 set subinterface \"{adapterName}\" mtu={rollbackValue} store=persistent";
        return await _commandExecutor.ExecuteAsync(command, dryRun, cancellationToken).ConfigureAwait(false);
    }

    private static async Task<int> DiscoverPathMtuAsync(string target, CancellationToken cancellationToken)
    {
        using var ping = new Ping();
        var options = new PingOptions(128, true);
        var buffer = new byte[1472];
        var timeout = 1200;
        var low = 1200;
        var high = 1472;
        var bestPayload = 0;

        while (low <= high)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var probe = (low + high) / 2;
            var probeBuffer = buffer.Take(probe).ToArray();
            PingReply? reply = null;
            try
            {
                reply = await ping.SendPingAsync(target, timeout, probeBuffer, options).ConfigureAwait(false);
            }
            catch
            {
                // Network may block DF probes.
            }

            if (reply is not null && reply.Status == IPStatus.Success)
            {
                bestPayload = probe;
                low = probe + 1;
            }
            else
            {
                high = probe - 1;
            }
        }

        return bestPayload == 0 ? 0 : bestPayload + 28;
    }
}
