using ArchuraNetworkOptimizer.Utilities;

namespace ArchuraNetworkOptimizer.Tests.TestDoubles;

public sealed class FakeCommandExecutor(Func<string, CommandExecutionResult>? handler = null) : ICommandExecutor
{
    private readonly Func<string, CommandExecutionResult> _handler =
        handler ?? (_ => new CommandExecutionResult { ExitCode = 0, StandardOutput = string.Empty });

    public Task<CommandExecutionResult> ExecuteAsync(string command, bool dryRun = false, CancellationToken cancellationToken = default)
    {
        var result = _handler(command);
        return Task.FromResult(new CommandExecutionResult
        {
            Command = string.IsNullOrWhiteSpace(result.Command) ? command : result.Command,
            ExitCode = result.ExitCode,
            StandardOutput = result.StandardOutput,
            StandardError = result.StandardError,
            IsDryRun = dryRun
        });
    }
}
