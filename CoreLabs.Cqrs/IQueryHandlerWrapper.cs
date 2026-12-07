namespace CoreLabs.Cqrs;

internal interface IQueryHandlerWrapper<TResult>
{
    Task<TResult> Handle(IQuery<TResult> query, CancellationToken ct);
}
