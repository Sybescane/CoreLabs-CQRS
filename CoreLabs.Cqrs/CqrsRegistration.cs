using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CoreLabs.Cqrs;

/// <summary>
/// Registration extensions for the CoreLabs.Cqrs dispatcher, handlers and pipeline behaviors.
/// </summary>
public static class CqrsRegistration
{
    /// <summary>
    /// Registers the dispatcher and the default no-op metrics sink.
    /// </summary>
    public static IServiceCollection AddCqrs(this IServiceCollection services)
    {
        services.TryAddScoped<IDispatcher, Dispatcher>();
        services.TryAddSingleton<ICqrsMetrics, NoopCqrsMetrics>();

        return services;
    }

    /// <summary>
    /// Adds an open-generic behavior for commands without a result.
    /// </summary>
    public static IServiceCollection AddCommandBehavior(
        this IServiceCollection services,
        Type behaviorType)
    {
        AddOpenGenericScoped(services, typeof(ICommandPipelineBehavior<>), behaviorType);
        return services;
    }

    /// <summary>
    /// Adds an open-generic behavior for commands with a result.
    /// </summary>
    public static IServiceCollection AddCommandResultBehavior(
        this IServiceCollection services,
        Type behaviorType)
    {
        AddOpenGenericScoped(services, typeof(ICommandPipelineBehavior<,>), behaviorType);
        return services;
    }

    /// <summary>
    /// Adds an open-generic behavior for queries.
    /// </summary>
    public static IServiceCollection AddQueryBehavior(
        this IServiceCollection services,
        Type behaviorType)
    {
        AddOpenGenericScoped(services, typeof(IQueryPipelineBehavior<,>), behaviorType);
        return services;
    }

    /// <summary>
    /// Adds logging pipeline behaviors for commands and queries.
    /// When an argument is <see langword="null"/>, the built-in logging behavior is used.
    /// </summary>
    public static IServiceCollection AddLoggingBehavior(
        this IServiceCollection services,
        Type? commandBehaviorType = null,
        Type? commandResultBehaviorType = null,
        Type? queryBehaviorType = null)
    {
        services.AddCommandBehavior(commandBehaviorType ?? typeof(LoggingCommandPipelineBehavior<>));
        services.AddCommandResultBehavior(commandResultBehaviorType ?? typeof(LoggingCommandPipelineBehavior<,>));
        services.AddQueryBehavior(queryBehaviorType ?? typeof(LoggingQueryPipelineBehavior<,>));

        return services;
    }

    /// <summary>
    /// Adds metrics pipeline behaviors for commands and queries and enables the built-in
    /// <see cref="CqrsMetrics"/> implementation unless a custom <see cref="ICqrsMetrics"/>
    /// was already registered. When an argument is <see langword="null"/>, the built-in
    /// metrics behavior is used.
    /// </summary>
    public static IServiceCollection AddMetricsBehavior(
        this IServiceCollection services,
        Type? commandBehaviorType = null,
        Type? commandResultBehaviorType = null,
        Type? queryBehaviorType = null)
    {
        var metricsDescriptor = services.LastOrDefault(descriptor => descriptor.ServiceType == typeof(ICqrsMetrics));

        if (metricsDescriptor is null)
        {
            services.AddSingleton<ICqrsMetrics, CqrsMetrics>();
        }
        else if (metricsDescriptor.ImplementationType == typeof(NoopCqrsMetrics))
        {
            services.Replace(ServiceDescriptor.Singleton<ICqrsMetrics, CqrsMetrics>());
        }

        services.AddCommandBehavior(commandBehaviorType ?? typeof(MetricsCommandPipelineBehavior<>));
        services.AddCommandResultBehavior(commandResultBehaviorType ?? typeof(MetricsCommandPipelineBehavior<,>));
        services.AddQueryBehavior(queryBehaviorType ?? typeof(MetricsQueryPipelineBehavior<,>));

        return services;
    }

    /// <summary>
    /// Registers a handler for a command without a result.
    /// Each command must have exactly one handler.
    /// </summary>
    public static IServiceCollection AddCommandHandler<TCommand, THandler>(
        this IServiceCollection services)
        where TCommand : ICommand
        where THandler : class, ICommandHandler<TCommand>
    {
        ThrowIfHandlerAlreadyRegistered(services, typeof(ICommandHandler<TCommand>));
        services.AddScoped<ICommandHandler<TCommand>, THandler>();
        return services;
    }

    /// <summary>
    /// Registers a handler for a command with a result.
    /// Each command must have exactly one handler.
    /// </summary>
    public static IServiceCollection AddCommandHandler<TCommand, TResult, THandler>(
        this IServiceCollection services)
        where TCommand : ICommand<TResult>
        where THandler : class, ICommandHandler<TCommand, TResult>
    {
        ThrowIfHandlerAlreadyRegistered(services, typeof(ICommandHandler<TCommand, TResult>));
        services.AddScoped<ICommandHandler<TCommand, TResult>, THandler>();
        return services;
    }

    /// <summary>
    /// Registers a handler for a query.
    /// Each query must have exactly one handler.
    /// </summary>
    public static IServiceCollection AddQueryHandler<TQuery, TResult, THandler>(
        this IServiceCollection services)
        where TQuery : IQuery<TResult>
        where THandler : class, IQueryHandler<TQuery, TResult>
    {
        ThrowIfHandlerAlreadyRegistered(services, typeof(IQueryHandler<TQuery, TResult>));
        services.AddScoped<IQueryHandler<TQuery, TResult>, THandler>();
        return services;
    }

    private static void ThrowIfHandlerAlreadyRegistered(IServiceCollection services, Type serviceType)
    {
        if (services.Any(descriptor => descriptor.ServiceType == serviceType))
        {
            throw new InvalidOperationException(
                $"A handler is already registered for {serviceType.FullName}. " +
                "Each command or query must have exactly one handler; remove the duplicate registration.");
        }
    }

    private static void AddOpenGenericScoped(
        IServiceCollection services,
        Type serviceType,
        Type implementationType)
    {
        if (!serviceType.IsGenericTypeDefinition)
            throw new ArgumentException("Service type must be an open generic type.", nameof(serviceType));

        if (!implementationType.IsGenericTypeDefinition)
            throw new ArgumentException("Behavior type must be an open generic type.", nameof(implementationType));

        if (serviceType.GetGenericArguments().Length != implementationType.GetGenericArguments().Length)
        {
            throw new ArgumentException(
                $"Behavior type {implementationType.Name} must have the same generic arity as {serviceType.Name}.",
                nameof(implementationType));
        }

        var implementsService = implementationType
            .GetInterfaces()
            .Any(type => type.IsGenericType && type.GetGenericTypeDefinition() == serviceType);

        if (!implementsService)
        {
            throw new ArgumentException(
                $"Behavior type {implementationType.Name} must implement {serviceType.Name}.",
                nameof(implementationType));
        }

        services.AddScoped(serviceType, implementationType);
    }
}
