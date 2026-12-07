namespace CoreLabs.Cqrs;

/// <summary>
/// Records outcome and duration of dispatched operations.
/// </summary>
public interface ICqrsMetrics
{
    /// <summary>
    /// Records a single completed operation.
    /// </summary>
    void Record(CqrsMetricsContext context);
}
