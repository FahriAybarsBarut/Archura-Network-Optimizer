using ArchuraNetworkOptimizer.Models;
using ArchuraNetworkOptimizer.Utilities;

namespace ArchuraNetworkOptimizer.Services;

public sealed class TcpOptimizerService(ICommandExecutor commandExecutor)
{
    private readonly ICommandExecutor _commandExecutor = commandExecutor;
    private static readonly StringComparer Comparer = StringComparer.OrdinalIgnoreCase;

    public async Task<TcpOptimizationReport> AnalyzeAsync(CancellationToken cancellationToken = default)
    {
        var result = await _commandExecutor.ExecuteAsync("netsh int tcp show global", cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        var settings = ParseNetshGlobalOutput(result.StandardOutput);
        var notes = new List<string>();

        AddNoteIf(settings, "Receive Window Auto-Tuning Level", value => !value.Contains("normal", StringComparison.OrdinalIgnoreCase),
            "Auto-tuning seviyesi normal degil. Throughput ve stabilite icin normal profil onerilebilir.", notes);

        AddNoteIf(settings, "Receive-Side Scaling State", value => !value.Contains("enabled", StringComparison.OrdinalIgnoreCase),
            "RSS devre disi gorunuyor. Destekleniyorsa etkinlestirilebilir.", notes);

        AddNoteIf(settings, "ECN Capability", value => value.Contains("enabled", StringComparison.OrdinalIgnoreCase),
            "ECN bazi hatlarda uyumsuzluk olusturabilir. Oyun profili icin test-first yaklasimi onerilir.", notes);

        AddNoteIf(settings, "RFC 1323 Timestamps", value => value.Contains("enabled", StringComparison.OrdinalIgnoreCase),
            "TCP timestamps acik. Her sistemde fayda saglamaz; benchmark sonrasinda karar verin.", notes);

        return new TcpOptimizationReport
        {
            RawSettings = settings,
            Notes = notes,
            UnsupportedSettings = Array.Empty<string>()
        };
    }

    public NetworkChangePlan BuildSafeProfilePlan()
    {
        var commands = new[]
        {
            "netsh int tcp show global",
            "netsh int tcp set global autotuninglevel=normal",
            "netsh int tcp set global rss=enabled",
            "netsh int tcp set global ecncapability=default",
            "netsh int tcp set global timestamps=disabled"
        };

        return new NetworkChangePlan
        {
            Title = "TCP Safe Profile",
            Description = "Daha guvenli oyun/indirme dengesi icin TCP global ayarlari.",
            Commands = commands,
            RegistryChanges = BuildGamingRegistryPlan(),
            RollbackCommands = BuildDefaultProfilePlan().Commands,
            ServicesAffected = Array.Empty<string>(),
            FilesTouched = Array.Empty<string>(),
            RequiresReboot = false
        };
    }

    public NetworkChangePlan BuildAggressiveProfilePlan()
    {
        var commands = new[]
        {
            "netsh int tcp show global",
            "netsh int tcp set global autotuninglevel=normal",
            "netsh int tcp set global rss=enabled",
            "netsh int tcp set global ecncapability=disabled",
            "netsh int tcp set global timestamps=disabled",
            "netsh int tcp set global chimney=disabled"
        };

        var registry = new Dictionary<string, string>(BuildGamingRegistryPlan())
        {
            ["HKLM\\SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\Multimedia\\SystemProfile\\NetworkThrottlingIndex"] = "0xffffffff (DWORD)",
            ["HKLM\\SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\Multimedia\\SystemProfile\\SystemResponsiveness"] = "10 (DWORD)"
        };

        return new NetworkChangePlan
        {
            Title = "TCP Aggressive Gaming Profile",
            Description = "Dusuk gecikme icin daha iddiali TCP ve multimedia ayarlari (test-first).",
            Commands = commands,
            RegistryChanges = registry,
            RollbackCommands = BuildDefaultProfilePlan().Commands,
            ServicesAffected = Array.Empty<string>(),
            FilesTouched = Array.Empty<string>(),
            RequiresReboot = false
        };
    }

    public NetworkChangePlan BuildDefaultProfilePlan()
    {
        return new NetworkChangePlan
        {
            Title = "Windows TCP Varsayilani",
            Description = "TCP ve multimedia ayarlari varsayilan davranisa yaklastirilir.",
            Commands = new[]
            {
                "netsh int tcp set global autotuninglevel=normal",
                "netsh int tcp set global rss=default",
                "netsh int tcp set global ecncapability=default",
                "netsh int tcp set global timestamps=default",
                "netsh int tcp set global chimney=default"
            },
            RegistryChanges = new Dictionary<string, string>
            {
                ["HKLM\\SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\Multimedia\\SystemProfile\\NetworkThrottlingIndex"] = "10 (DWORD)",
                ["HKLM\\SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\Multimedia\\SystemProfile\\SystemResponsiveness"] = "20 (DWORD)"
            },
            RollbackCommands = Array.Empty<string>(),
            ServicesAffected = Array.Empty<string>(),
            FilesTouched = Array.Empty<string>(),
            RequiresReboot = false
        };
    }

    public async Task<IReadOnlyList<CommandExecutionResult>> ApplyPlanAsync(
        NetworkChangePlan plan,
        bool dryRun = false,
        CancellationToken cancellationToken = default)
    {
        var executionResults = new List<CommandExecutionResult>();

        foreach (var command in plan.Commands)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var execution = await _commandExecutor.ExecuteAsync(command, dryRun, cancellationToken).ConfigureAwait(false);
            executionResults.Add(NormalizeUnsupportedResponse(command, execution));
        }

        foreach (var kvp in plan.RegistryChanges)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var command = BuildRegistryCommand(kvp.Key, kvp.Value);
            var execution = await _commandExecutor.ExecuteAsync(command, dryRun, cancellationToken).ConfigureAwait(false);
            executionResults.Add(NormalizeUnsupportedResponse(command, execution));
        }

        return executionResults;
    }

    private static Dictionary<string, string> ParseNetshGlobalOutput(string output)
    {
        var lines = output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
        var dict = new Dictionary<string, string>(Comparer);

        foreach (var line in lines)
        {
            var parts = line.Split(':', 2);
            if (parts.Length != 2)
            {
                continue;
            }

            var key = parts[0].Trim();
            var value = parts[1].Trim();
            if (!string.IsNullOrWhiteSpace(key))
            {
                dict[key] = value;
            }
        }

        return dict;
    }

    private static IReadOnlyDictionary<string, string> BuildGamingRegistryPlan() =>
        new Dictionary<string, string>
        {
            ["HKLM\\SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\Multimedia\\SystemProfile\\NetworkThrottlingIndex"] = "0xffffffff (DWORD)",
            ["HKLM\\SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\Multimedia\\SystemProfile\\SystemResponsiveness"] = "10 (DWORD)",
            ["HKLM\\SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\Multimedia\\SystemProfile\\Tasks\\Games\\Priority"] = "6 (DWORD)"
        };

    private static void AddNoteIf(
        IReadOnlyDictionary<string, string> settings,
        string key,
        Func<string, bool> predicate,
        string note,
        ICollection<string> notes)
    {
        if (settings.TryGetValue(key, out var value) && predicate(value))
        {
            notes.Add(note);
        }
    }

    private static string BuildRegistryCommand(string fullPathWithValue, string payload)
    {
        var separator = fullPathWithValue.LastIndexOf('\\');
        if (separator <= 0)
        {
            return "Write-Output 'Registry path parse error'";
        }

        var path = fullPathWithValue[..separator];
        var valueName = fullPathWithValue[(separator + 1)..];

        var normalized = payload.Trim();
        var isDword = normalized.Contains("(DWORD)", StringComparison.OrdinalIgnoreCase);
        var data = normalized.Replace("(DWORD)", string.Empty, StringComparison.OrdinalIgnoreCase).Trim();
        var type = isDword ? "REG_DWORD" : "REG_SZ";

        return $"reg add \"{path}\" /v \"{valueName}\" /t {type} /d {data} /f";
    }

    private static CommandExecutionResult NormalizeUnsupportedResponse(string command, CommandExecutionResult result)
    {
        if (result.ExitCode == 0)
        {
            return result;
        }

        var raw = $"{result.StandardOutput} {result.StandardError}";
        if (raw.Contains("The parameter is incorrect", StringComparison.OrdinalIgnoreCase) ||
            raw.Contains("is not recognized", StringComparison.OrdinalIgnoreCase) ||
            raw.Contains("The requested operation requires elevation", StringComparison.OrdinalIgnoreCase))
        {
            return new CommandExecutionResult
            {
                Command = command,
                ExitCode = 0,
                StandardOutput = $"UnsupportedOrRestricted: {raw}".Trim(),
                IsDryRun = result.IsDryRun
            };
        }

        return result;
    }
}
