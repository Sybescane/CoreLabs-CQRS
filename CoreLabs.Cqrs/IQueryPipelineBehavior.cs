namespace CoreLabs.Cqrs;

/// <summary>
/// Continuation of a query pipeline.
/// </summary>
public delegate Task<TResult> QueryHandlerDelegate<TResult>(CancellationToken ct);

/// <summary>
/// A behavior that wraps the handling of a query. Behaviors execute in registration order
/// around the handler.
/// </summary>
public interface IQueryPipelineBehavior<TQuery, TResult>
    where TQuery : IQuery<TResult>
{
    /// <summary>
    /// Executes the behavior and invokes <paramref name="next"/> to continue the pipeline.
    /// </summary>
    Task<TResult> Handle(TQuery query, QueryHandlerDelegate<TResult> next, CancellationToken ct);
}
