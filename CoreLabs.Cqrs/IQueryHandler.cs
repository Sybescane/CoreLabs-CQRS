namespace CoreLabs.Cqrs;

/// <summary>
/// Handles a query and produces a result.
/// </summary>
public interface IQueryHandler<in TQuery, TResult>
    where TQuery : IQuery<TResult>
{
    /// <summary>
    /// Handles the query and returns its result.
    /// </summary>
    Task<TResult> Handle(TQuery query, CancellationToken ct = default);
}
