using System.Diagnostics.Metrics;

namespace CoreLabs.Cqrs;

/// <summary>
/// <see cref="ICqrsMetrics"/> implementation backed by <see cref="Meter"/>:
/// a counter of operations and a duration histogram.
/// </summary>
public sealed class CqrsMetrics : ICqrsMetrics
{
    /// <summary>
    /// Name of the meter used for all instruments.
    /// </summary>
    public const string MeterName = "CoreLabs.Cqrs";

    private static readonly Meter Meter = new(MeterName);

    private static readonly Counter<long> Operations = Meter.CreateCounter<long>("cqrs_operations_total");

    private static readonly Histogram<double> Duration = Meter.CreateHistogram<double>("cqrs_operation_duration_ms");

    /// <inheritdoc />
    public void Record(CqrsMetricsContext context)
    {
        var tags = Tags(context);

        Operations.Add(1, tags);
        Duration.Record(context.Elapsed.TotalMilliseconds, tags);
    }

    private static KeyValuePair<string, object?>[] Tags(CqrsMetricsContext context)
    {
        return
        [
            new("kind", context.Kind.ToString()),
            new("operation", context.OperationType.Name),
            new("result", context.ResultType?.Name),
            new("status", context.Succeeded ? "succeeded" : "failed"),
            new("exception", context.Exception?.GetType().Name)
        ];
    }
}
