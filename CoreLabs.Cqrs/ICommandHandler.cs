namespace CoreLabs.Cqrs;

/// <summary>
/// Handles a command without a result.
/// </summary>
public interface ICommandHandler<in TCommand>
    where TCommand : ICommand
{
    /// <summary>
    /// Handles the command.
    /// </summary>
    Task Handle(TCommand command, CancellationToken ct = default);
}

/// <summary>
/// Handles a command and produces a result.
/// </summary>
public interface ICommandHandler<in TCommand, TResult>
    where TCommand : ICommand<TResult>
{
    /// <summary>
    /// Handles the command and returns its result.
    /// </summary>
    Task<TResult> Handle(TCommand command, CancellationToken ct = default);
}
