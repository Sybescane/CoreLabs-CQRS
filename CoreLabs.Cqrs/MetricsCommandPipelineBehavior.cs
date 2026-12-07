using System.Diagnostics;

namespace CoreLabs.Cqrs;

/// <summary>
/// Records outcome and duration of commands without a result to <see cref="ICqrsMetrics"/>.
/// </summary>
public sealed class MetricsCommandPipelineBehavior<TCommand>(ICqrsMetrics metrics)
    : ICommandPipelineBehavior<TCommand>
    where TCommand : ICommand
{
    /// <inheritdoc />
    public async Task Handle(TCommand command, CommandHandlerDelegate next, CancellationToken ct)
    {
        var startedAt = Stopwatch.GetTimestamp();

        try
        {
            await next(ct);

            metrics.Record(new CqrsMetricsContext(
                CqrsOperationKind.Command,
                typeof(TCommand),
                null,
                Stopwatch.GetElapsedTime(startedAt),
                true,
                null));
        }
        catch (Exception ex)
        {
            metrics.Record(new CqrsMetricsContext(
                CqrsOperationKind.Command,
                typeof(TCommand),
                null,
                Stopwatch.GetElapsedTime(startedAt),
                false,
                ex));

            throw;
        }
    }
}

/// <summary>
/// Records outcome and duration of commands with a result to <see cref="ICqrsMetrics"/>.
/// </summary>
public sealed class MetricsCommandPipelineBehavior<TCommand, TResult>(ICqrsMetrics metrics)
    : ICommandPipelineBehavior<TCommand, TResult>
    where TCommand : ICommand<TResult>
{
    /// <inheritdoc />
    public async Task<TResult> Handle(
        TCommand command,
        CommandHandlerDelegate<TResult> next,
        CancellationToken ct)
    {
        var startedAt = Stopwatch.GetTimestamp();

        try
        {
            var result = await next(ct);

            metrics.Record(new CqrsMetricsContext(
                CqrsOperationKind.Command,
                typeof(TCommand),
                typeof(TResult),
                Stopwatch.GetElapsedTime(startedAt),
                true,
                null));

            return result;
        }
        catch (Exception ex)
        {
            metrics.Record(new CqrsMetricsContext(
                CqrsOperationKind.Command,
                typeof(TCommand),
                typeof(TResult),
                Stopwatch.GetElapsedTime(startedAt),
                false,
                ex));

            throw;
        }
    }
}
