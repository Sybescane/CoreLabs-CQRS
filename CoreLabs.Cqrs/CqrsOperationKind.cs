namespace CoreLabs.Cqrs;

/// <summary>
/// Kind of a dispatched operation.
/// </summary>
public enum CqrsOperationKind
{
    /// <summary>A command (with or without a result).</summary>
    Command,

    /// <summary>A query.</summary>
    Query
}
