namespace CoreLabs.Cqrs;

internal sealed class CommandHandlerWrapper<TCommand>(
    ICommandHandler<TCommand> handler,
    IEnumerable<ICommandPipelineBehavior<TCommand>> behaviors)
    : ICommandHandlerWrapper
    where TCommand : ICommand
{
    public Task Handle(ICommand command, CancellationToken ct)
    {
        var typedCommand = (TCommand)command;
        CommandHandlerDelegate next = token => handler.Handle(typedCommand, token);

        foreach (var behavior in behaviors.Reverse())
        {
            var currentNext = next;
            next = token => behavior.Handle(typedCommand, currentNext, token);
        }

        return next(ct);
    }
}

internal sealed class CommandHandlerWrapper<TCommand, TResult>(
    ICommandHandler<TCommand, TResult> handler,
    IEnumerable<ICommandPipelineBehavior<TCommand, TResult>> behaviors)
    : ICommandHandlerWrapper<TResult>
    where TCommand : ICommand<TResult>
{
    public Task<TResult> Handle(ICommand<TResult> command, CancellationToken ct)
    {
        var typedCommand = (TCommand)command;
        CommandHandlerDelegate<TResult> next = token => handler.Handle(typedCommand, token);

        foreach (var behavior in behaviors.Reverse())
        {
            var currentNext = next;
            next = token => behavior.Handle(typedCommand, currentNext, token);
        }

        return next(ct);
    }
}
