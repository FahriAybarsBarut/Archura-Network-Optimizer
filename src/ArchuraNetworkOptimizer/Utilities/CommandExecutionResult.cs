namespace ArchuraNetworkOptimizer.Utilities;

public sealed class CommandExecutionResult
{
    public string Command { get; init; } = string.Empty;
    public string StandardOutput { get; init; } = string.Empty;
    public string StandardError { get; init; } = string.Empty;
    public int ExitCode { get; init; }
    public bool IsDryRun { get; init; }
}
