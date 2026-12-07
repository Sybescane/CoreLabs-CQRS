using System.Diagnostics.CodeAnalysis;

namespace CoreLabs.Cqrs;

/// <summary>
/// Dispatches commands and queries to their handlers through the configured pipeline behaviors.
/// </summary>
public interface IDispatcher
{
    /// <summary>
    /// Sends a command without a result to its handler. The handler is resolved by the runtime type of
    /// <paramref name="command"/>.
    /// </summary>
    [RequiresUnreferencedCode("Resolves the handler by runtime type via reflection. Use Send<TCommand> for trimming/NativeAOT compatibility.")]
    [RequiresDynamicCode("Resolves the handler by runtime type via reflection. Use Send<TCommand> for trimming/NativeAOT compatibility.")]
    Task Send(ICommand command, CancellationToken ct = default);

    /// <summary>
    /// Sends a command without a result to its handler.
    /// </summary>
    Task Send<TCommand>(TCommand command, CancellationToken ct = default)
        where TCommand : ICommand;

    /// <summary>
    /// Sends a command to its handler and returns its result. The handler is resolved by the runtime type of
    /// <paramref name="command"/>.
    /// </summary>
    [RequiresUnreferencedCode("Resolves the handler by runtime type via reflection and is not compatible with trimming/NativeAOT.")]
    [RequiresDynamicCode("Resolves the handler by runtime type via reflection and is not compatible with trimming/NativeAOT.")]
    Task<TResult> Send<TResult>(ICommand<TResult> command, CancellationToken ct = default);

    /// <summary>
    /// Executes a query and returns its result. The handler is resolved by the runtime type of
    /// <paramref name="query"/>.
    /// </summary>
    [RequiresUnreferencedCode("Resolves the handler by runtime type via reflection and is not compatible with trimming/NativeAOT.")]
    [RequiresDynamicCode("Resolves the handler by runtime type via reflection and is not compatible with trimming/NativeAOT.")]
    Task<TResult> Query<TResult>(IQuery<TResult> query, CancellationToken ct = default);
}
