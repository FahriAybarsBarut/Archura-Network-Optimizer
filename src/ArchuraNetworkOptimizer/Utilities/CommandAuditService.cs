using System.Text.RegularExpressions;

namespace ArchuraNetworkOptimizer.Utilities;

public sealed class CommandAuditService
{
    private static readonly Regex SensitiveValuePattern = new(
        "(password|passwd|token|apikey|secret)\\s*=\\s*([^\\s;]+)",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private readonly List<string> _entries = new();
    private readonly object _sync = new();

    public IReadOnlyList<string> Entries
    {
        get
        {
            lock (_sync)
            {
                return _entries.ToArray();
            }
        }
    }

    public void LogCommand(string command, bool dryRun)
    {
        var mode = dryRun ? "DRY-RUN" : "EXEC";
        var sanitized = SensitiveValuePattern.Replace(command, "$1=***");
        var entry = $"{DateTimeOffset.UtcNow:O} [{mode}] {sanitized}";

        lock (_sync)
        {
            _entries.Add(entry);
        }
    }
}
