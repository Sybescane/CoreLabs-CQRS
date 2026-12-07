namespace CoreLabs.Cqrs;

internal interface ICommandHandlerWrapper
{
    Task Handle(ICommand command, CancellationToken ct);
}

internal interface ICommandHandlerWrapper<TResult>
{
    Task<TResult> Handle(ICommand<TResult> command, CancellationToken ct);
}
