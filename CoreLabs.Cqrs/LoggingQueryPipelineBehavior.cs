using System.Diagnostics;
using Microsoft.Extensions.Logging;

namespace CoreLabs.Cqrs;

/// <summary>
/// Logs start, completion and failure of queries, including the elapsed time.
/// </summary>
public sealed class LoggingQueryPipelineBehavior<TQuery, TResult>(
    ILogger<LoggingQueryPipelineBehavior<TQuery, TResult>> logger)
    : IQueryPipelineBehavior<TQuery, TResult>
    where TQuery : IQuery<TResult>
{
    /// <inheritdoc />
    public async Task<TResult> Handle(
        TQuery query,
        QueryHandlerDelegate<TResult> next,
        CancellationToken ct)
    {
        var operationName = typeof(TQuery).Name;
        var startedAt = Stopwatch.GetTimestamp();

        logger.LogInformation("Handling query {QueryName}", operationName);

        try
        {
            var result = await next(ct);

            logger.LogInformation(
                "Handled query {QueryName} in {ElapsedMs} ms",
                operationName,
                Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds);

            return result;
        }
        catch (Exception ex)
        {
            logger.LogError(
                ex,
                "Query {QueryName} failed after {ElapsedMs} ms",
                operationName,
                Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds);

            throw;
        }
    }
}
