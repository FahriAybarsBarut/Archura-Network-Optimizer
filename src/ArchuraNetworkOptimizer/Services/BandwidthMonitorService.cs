using System.Diagnostics;
using System.Text.Json;
using ArchuraNetworkOptimizer.Models;
using ArchuraNetworkOptimizer.Utilities;

namespace ArchuraNetworkOptimizer.Services;

public sealed class BandwidthMonitorService(ICommandExecutor commandExecutor)
{
    private readonly ICommandExecutor _commandExecutor = commandExecutor;

    public async Task<IReadOnlyList<BandwidthProcessInfo>> GetActiveProcessBandwidthAsync(
        CancellationToken cancellationToken = default)
    {
        const string command =
            "Get-NetTCPConnection -State Established | Select-Object OwningProcess,RemoteAddress,RemotePort | ConvertTo-Json -Compress";

        var result = await _commandExecutor.ExecuteAsync(command, cancellationToken: cancellationToken).ConfigureAwait(false);
        if (result.ExitCode != 0 || string.IsNullOrWhiteSpace(result.StandardOutput))
        {
            return Array.Empty<BandwidthProcessInfo>();
        }

        var entries = ParseConnectionEntries(result.StandardOutput);
        var grouped = entries
            .GroupBy(e => e.Pid)
            .Select(group =>
            {
                var process = TryGetProcess(group.Key);
                var endpoints = group
                    .Select(e => $"{e.RemoteAddress}:{e.RemotePort}")
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .Take(20)
                    .ToArray();

                // Without kernel ETW counters we can only offer conservative estimation.
                var estimatedDown = group.Count() * 32_000d;
                var estimatedUp = group.Count() * 16_000d;

                return new BandwidthProcessInfo
                {
                    ProcessName = process?.ProcessName ?? "Unknown",
                    Pid = group.Key,
                    Path = process?.MainModule?.FileName ?? "AccessDeniedOrUnknown",
                    EstimatedDownloadBytesPerSec = estimatedDown,
                    EstimatedUploadBytesPerSec = estimatedUp,
                    ConnectionCount = group.Count(),
                    RemoteEndpoints = endpoints
                };
            })
            .OrderByDescending(p => p.EstimatedDownloadBytesPerSec)
            .ToArray();

        return grouped;
    }

    public IReadOnlyList<BandwidthProcessInfo> Sort(
        IReadOnlyList<BandwidthProcessInfo> processes,
        string sortBy)
    {
        return sortBy switch
        {
            "upload" => processes.OrderByDescending(p => p.EstimatedUploadBytesPerSec).ToArray(),
            "connections" => processes.OrderByDescending(p => p.ConnectionCount).ToArray(),
            _ => processes.OrderByDescending(p => p.EstimatedDownloadBytesPerSec).ToArray()
        };
    }

    public async Task ExportCsvAsync(
        IReadOnlyList<BandwidthProcessInfo> processes,
        string destinationPath,
        CancellationToken cancellationToken = default)
    {
        var lines = new List<string>
        {
            "ProcessName,Pid,Path,EstimatedDownloadBytesPerSec,EstimatedUploadBytesPerSec,ConnectionCount,RemoteEndpoints"
        };

        lines.AddRange(processes.Select(p =>
            $"{EscapeCsv(p.ProcessName)},{p.Pid},{EscapeCsv(p.Path)},{p.EstimatedDownloadBytesPerSec:F0},{p.EstimatedUploadBytesPerSec:F0},{p.ConnectionCount},{EscapeCsv(string.Join(" | ", p.RemoteEndpoints))}"));

        await File.WriteAllLinesAsync(destinationPath, lines, cancellationToken).ConfigureAwait(false);
    }

    public string BuildTerminateProcessCommand(int pid, bool isSystemProcess)
    {
        var warning = isSystemProcess
            ? "Write-Warning 'System process detected. Confirm manually before terminating.'; "
            : string.Empty;

        return $"{warning}taskkill /PID {pid}";
    }

    private static Process? TryGetProcess(int pid)
    {
        try
        {
            return Process.GetProcessById(pid);
        }
        catch
        {
            return null;
        }
    }

    private static string EscapeCsv(string value)
    {
        if (!value.Contains(',') && !value.Contains('"') && !value.Contains('\n'))
        {
            return value;
        }

        return $"\"{value.Replace("\"", "\"\"")}\"";
    }

    private static IReadOnlyList<(int Pid, string RemoteAddress, int RemotePort)> ParseConnectionEntries(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;

            return root.ValueKind switch
            {
                JsonValueKind.Array => root.EnumerateArray().Select(ParseEntry).Where(e => e.Pid > 0).ToArray(),
                JsonValueKind.Object => new[] { ParseEntry(root) }.Where(e => e.Pid > 0).ToArray(),
                _ => Array.Empty<(int Pid, string RemoteAddress, int RemotePort)>()
            };
        }
        catch
        {
            return Array.Empty<(int Pid, string RemoteAddress, int RemotePort)>();
        }
    }

    private static (int Pid, string RemoteAddress, int RemotePort) ParseEntry(JsonElement element)
    {
        var pid = element.TryGetProperty("OwningProcess", out var p) ? p.GetInt32() : 0;
        var remoteAddress = element.TryGetProperty("RemoteAddress", out var ra) ? ra.GetString() ?? string.Empty : string.Empty;
        var remotePort = element.TryGetProperty("RemotePort", out var rp) && rp.ValueKind == JsonValueKind.Number ? rp.GetInt32() : 0;
        return (pid, remoteAddress, remotePort);
    }
}
