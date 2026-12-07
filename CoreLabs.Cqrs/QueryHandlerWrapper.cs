namespace CoreLabs.Cqrs;

internal sealed class QueryHandlerWrapper<TQuery, TResult>(
    IQueryHandler<TQuery, TResult> handler,
    IEnumerable<IQueryPipelineBehavior<TQuery, TResult>> behaviors)
    : IQueryHandlerWrapper<TResult>
    where TQuery : IQuery<TResult>
{
    public Task<TResult> Handle(IQuery<TResult> query, CancellationToken ct)
    {
        var typedQuery = (TQuery)query;
        QueryHandlerDelegate<TResult> next = token => handler.Handle(typedQuery, token);

        foreach (var behavior in behaviors.Reverse())
        {
            var currentNext = next;
            next = token => behavior.Handle(typedQuery, currentNext, token);
        }

        return next(ct);
    }
}
