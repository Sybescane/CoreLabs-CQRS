namespace CoreLabs.Cqrs;

/// <summary>
/// Continuation of a command pipeline without a result.
/// </summary>
public delegate Task CommandHandlerDelegate(CancellationToken ct);

/// <summary>
/// Continuation of a command pipeline with a result.
/// </summary>
public delegate Task<TResult> CommandHandlerDelegate<TResult>(CancellationToken ct);

/// <summary>
/// A behavior that wraps the handling of a command without a result. Behaviors execute
/// in registration order around the handler.
/// </summary>
public interface ICommandPipelineBehavior<TCommand>
    where TCommand : ICommand
{
    /// <summary>
    /// Executes the behavior and invokes <paramref name="next"/> to continue the pipeline.
    /// </summary>
    Task Handle(TCommand command, CommandHandlerDelegate next, CancellationToken ct);
}

/// <summary>
/// A behavior that wraps the handling of a command with a result. Behaviors execute
/// in registration order around the handler.
/// </summary>
public interface ICommandPipelineBehavior<TCommand, TResult>
    where TCommand : ICommand<TResult>
{
    /// <summary>
    /// Executes the behavior and invokes <paramref name="next"/> to continue the pipeline.
    /// </summary>
    Task<TResult> Handle(TCommand command, CommandHandlerDelegate<TResult> next, CancellationToken ct);
}
