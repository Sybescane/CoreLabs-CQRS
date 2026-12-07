namespace CoreLabs.Cqrs;

/// <summary>
/// Metrics sink that discards all records.
/// </summary>
public sealed class NoopCqrsMetrics : ICqrsMetrics
{
    /// <inheritdoc />
    public void Record(CqrsMetricsContext context)
    {
    }
}
