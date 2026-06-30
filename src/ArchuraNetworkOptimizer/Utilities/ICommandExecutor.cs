namespace ArchuraNetworkOptimizer.Utilities;

public interface ICommandExecutor
{
    Task<CommandExecutionResult> ExecuteAsync(string command, bool dryRun = false, CancellationToken cancellationToken = default);
}
