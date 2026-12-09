using System.Diagnostics;

namespace CoreLabs.Cqrs;

/// <summary>
/// Creates an <see cref="Activity"/> span for each command without a result via
/// <see cref="CqrsDiagnostics.ActivitySource"/>.
/// </summary>
public sealed class TracingCommandPipelineBehavior<TCommand>
    : ICommandPipelineBehavior<TCommand>
    where TCommand : ICommand
{
    /// <inheritdoc />
    public async Task Handle(TCommand command, CommandHandlerDelegate next, CancellationToken ct)
    {
        using var activity = CqrsDiagnostics.StartActivity(CqrsOperationKind.Command, typeof(TCommand), null);

        try
        {
            await next(ct);
            activity?.SetStatus(ActivityStatusCode.Ok);
        }
        catch (Exception ex)
        {
            CqrsDiagnostics.RecordError(activity, ex);
            throw;
        }
    }
}

/// <summary>
/// Creates an <see cref="Activity"/> span for each command with a result via
/// <see cref="CqrsDiagnostics.ActivitySource"/>.
/// </summary>
public sealed class TracingCommandPipelineBehavior<TCommand, TResult>
    : ICommandPipelineBehavior<TCommand, TResult>
    where TCommand : ICommand<TResult>
{
    /// <inheritdoc />
    public async Task<TResult> Handle(
        TCommand command,
        CommandHandlerDelegate<TResult> next,
        CancellationToken ct)
    {
        using var activity = CqrsDiagnostics.StartActivity(
            CqrsOperationKind.Command,
            typeof(TCommand),
            typeof(TResult));

        try
        {
            var result = await next(ct);
            activity?.SetStatus(ActivityStatusCode.Ok);
            return result;
        }
        catch (Exception ex)
        {
            CqrsDiagnostics.RecordError(activity, ex);
            throw;
        }
    }
}
