using System.Diagnostics;
using Microsoft.Extensions.Logging;

namespace CoreLabs.Cqrs;

/// <summary>
/// Logs start, completion and failure of commands without a result, including the elapsed time.
/// </summary>
public sealed class LoggingCommandPipelineBehavior<TCommand>(
    ILogger<LoggingCommandPipelineBehavior<TCommand>> logger)
    : ICommandPipelineBehavior<TCommand>
    where TCommand : ICommand
{
    /// <inheritdoc />
    public async Task Handle(TCommand command, CommandHandlerDelegate next, CancellationToken ct)
    {
        var operationName = typeof(TCommand).Name;
        var startedAt = Stopwatch.GetTimestamp();

        logger.LogInformation("Handling command {CommandName}", operationName);

        try
        {
            await next(ct);

            logger.LogInformation(
                "Handled command {CommandName} in {ElapsedMs} ms",
                operationName,
                Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds);
        }
        catch (Exception ex)
        {
            logger.LogError(
                ex,
                "Command {CommandName} failed after {ElapsedMs} ms",
                operationName,
                Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds);

            throw;
        }
    }
}

/// <summary>
/// Logs start, completion and failure of commands with a result, including the elapsed time.
/// </summary>
public sealed class LoggingCommandPipelineBehavior<TCommand, TResult>(
    ILogger<LoggingCommandPipelineBehavior<TCommand, TResult>> logger)
    : ICommandPipelineBehavior<TCommand, TResult>
    where TCommand : ICommand<TResult>
{
    /// <inheritdoc />
    public async Task<TResult> Handle(
        TCommand command,
        CommandHandlerDelegate<TResult> next,
        CancellationToken ct)
    {
        var operationName = typeof(TCommand).Name;
        var startedAt = Stopwatch.GetTimestamp();

        logger.LogInformation("Handling command {CommandName}", operationName);

        try
        {
            var result = await next(ct);

            logger.LogInformation(
                "Handled command {CommandName} in {ElapsedMs} ms",
                operationName,
                Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds);

            return result;
        }
        catch (Exception ex)
        {
            logger.LogError(
                ex,
                "Command {CommandName} failed after {ElapsedMs} ms",
                operationName,
                Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds);

            throw;
        }
    }
}
