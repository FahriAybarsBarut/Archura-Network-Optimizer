using System.Diagnostics;
using System.Text;

namespace ArchuraNetworkOptimizer.Utilities;

public sealed class PowerShellCommandExecutor(CommandAuditService auditService) : ICommandExecutor
{
    private readonly CommandAuditService _auditService = auditService;

    public async Task<CommandExecutionResult> ExecuteAsync(
        string command,
        bool dryRun = false,
        CancellationToken cancellationToken = default)
    {
        _auditService.LogCommand(command, dryRun);

        if (dryRun)
        {
            return new CommandExecutionResult
            {
                Command = command,
                IsDryRun = true,
                ExitCode = 0
            };
        }

        using var process = new Process();
        process.StartInfo = new ProcessStartInfo
        {
            FileName = "powershell",
            Arguments = $"-NoProfile -NonInteractive -Command \"{command.Replace("\"", "\\\"")}\"",
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        var stdOut = new StringBuilder();
        var stdErr = new StringBuilder();

        process.OutputDataReceived += (_, e) =>
        {
            if (e.Data is not null)
            {
                stdOut.AppendLine(e.Data);
            }
        };

        process.ErrorDataReceived += (_, e) =>
        {
            if (e.Data is not null)
            {
                stdErr.AppendLine(e.Data);
            }
        };

        process.Start();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        await process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);

        return new CommandExecutionResult
        {
            Command = command,
            ExitCode = process.ExitCode,
            StandardOutput = stdOut.ToString().Trim(),
            StandardError = stdErr.ToString().Trim(),
            IsDryRun = false
        };
    }
}
