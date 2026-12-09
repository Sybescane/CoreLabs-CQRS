using System.Diagnostics;

namespace CoreLabs.Cqrs;

/// <summary>
/// Creates an <see cref="Activity"/> span for each query via
/// <see cref="CqrsDiagnostics.ActivitySource"/>.
/// </summary>
public sealed class TracingQueryPipelineBehavior<TQuery, TResult>
    : IQueryPipelineBehavior<TQuery, TResult>
    where TQuery : IQuery<TResult>
{
    /// <inheritdoc />
    public async Task<TResult> Handle(
        TQuery query,
        QueryHandlerDelegate<TResult> next,
        CancellationToken ct)
    {
        using var activity = CqrsDiagnostics.StartActivity(CqrsOperationKind.Query, typeof(TQuery), typeof(TResult));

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
