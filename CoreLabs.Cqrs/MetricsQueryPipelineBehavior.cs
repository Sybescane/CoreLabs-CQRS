using System.Diagnostics;

namespace CoreLabs.Cqrs;

/// <summary>
/// Records outcome and duration of queries to <see cref="ICqrsMetrics"/>.
/// </summary>
public sealed class MetricsQueryPipelineBehavior<TQuery, TResult>(ICqrsMetrics metrics)
    : IQueryPipelineBehavior<TQuery, TResult>
    where TQuery : IQuery<TResult>
{
    /// <inheritdoc />
    public async Task<TResult> Handle(
        TQuery query,
        QueryHandlerDelegate<TResult> next,
        CancellationToken ct)
    {
        var startedAt = Stopwatch.GetTimestamp();

        try
        {
            var result = await next(ct);

            metrics.Record(new CqrsMetricsContext(
                CqrsOperationKind.Query,
                typeof(TQuery),
                typeof(TResult),
                Stopwatch.GetElapsedTime(startedAt),
                true,
                null));

            return result;
        }
        catch (Exception ex)
        {
            metrics.Record(new CqrsMetricsContext(
                CqrsOperationKind.Query,
                typeof(TQuery),
                typeof(TResult),
                Stopwatch.GetElapsedTime(startedAt),
                false,
                ex));

            throw;
        }
    }
}
