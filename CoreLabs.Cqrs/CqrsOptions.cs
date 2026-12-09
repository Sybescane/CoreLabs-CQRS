using System.Reflection;
using Microsoft.Extensions.DependencyInjection;

namespace CoreLabs.Cqrs;

/// <summary>
/// Configuration for <see cref="CqrsRegistration.AddCqrs(IServiceCollection, Action{CqrsOptions}?)"/>.
/// </summary>
public sealed class CqrsOptions
{
    internal List<Assembly> HandlerAssemblies { get; } = [];

    internal List<Type> OpenBehaviors { get; } = [];

    /// <summary>
    /// Lifetime used for handler registrations. Defaults to <see cref="ServiceLifetime.Scoped"/>.
    /// </summary>
    public ServiceLifetime HandlerLifetime { get; set; } = ServiceLifetime.Scoped;

    /// <summary>
    /// Registers all command and query handlers found in <paramref name="assembly"/>.
    /// </summary>
    public CqrsOptions RegisterHandlersFromAssembly(Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        HandlerAssemblies.Add(assembly);
        return this;
    }

    /// <summary>
    /// Registers all command and query handlers found in the assembly that contains
    /// <typeparamref name="T"/>.
    /// </summary>
    public CqrsOptions RegisterHandlersFromAssemblyContaining<T>()
        => RegisterHandlersFromAssembly(typeof(T).Assembly);

    /// <summary>
    /// Adds an open-generic pipeline behavior. The behavior kind (command, command with result
    /// or query) is inferred from the implemented interface.
    /// </summary>
    public CqrsOptions AddOpenBehavior(Type openBehaviorType)
    {
        ArgumentNullException.ThrowIfNull(openBehaviorType);
        OpenBehaviors.Add(openBehaviorType);
        return this;
    }
}
