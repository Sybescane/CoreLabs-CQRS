namespace CoreLabs.Cqrs;

/// <summary>
/// Details of a completed command or query passed to <see cref="ICqrsMetrics"/>.
/// </summary>
public readonly record struct CqrsMetricsContext(
    CqrsOperationKind Kind,
    Type OperationType,
    Type? ResultType,
    TimeSpan Elapsed,
    bool Succeeded,
    Exception? Exception);
