using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CoreLabs.Cqrs;

/// <summary>
/// Registration extensions for the CoreLabs.Cqrs dispatcher, handlers and pipeline behaviors.
/// </summary>
public static class CqrsRegistration
{
    /// <summary>
    /// Registers the dispatcher and the default no-op metrics sink. Use
    /// <paramref name="configure"/> to scan assemblies for handlers, change the handler
    /// lifetime and add open behaviors in one place.
    /// </summary>
    public static IServiceCollection AddCqrs(
        this IServiceCollection services,
        Action<CqrsOptions>? configure = null)
    {
        var options = new CqrsOptions();
        configure?.Invoke(options);

        services.TryAddScoped<IDispatcher, Dispatcher>();
        services.TryAddSingleton<ICqrsMetrics, NoopCqrsMetrics>();

        services.Replace(ServiceDescriptor.Singleton(options));

        var registry = GetRegistry(services) ?? new CqrsRequestRegistry();
        services.Replace(ServiceDescriptor.Singleton(registry));

        foreach (var behaviorType in options.OpenBehaviors)
        {
            services.AddOpenBehavior(behaviorType);
        }

        CqrsAssemblyScanner.RegisterHandlers(
            services,
            options.HandlerAssemblies,
            options.HandlerLifetime,
            registry);

        return services;
    }

    /// <summary>
    /// Adds an open-generic pipeline behavior. The behavior kind (command, command with result
    /// or query) is inferred from the implemented interface. Registering the same behavior type
    /// twice throws an <see cref="InvalidOperationException"/>.
    /// </summary>
    public static IServiceCollection AddOpenBehavior(
        this IServiceCollection services,
        Type behaviorType)
    {
        ArgumentNullException.ThrowIfNull(behaviorType);

        var registered = false;

        foreach (var interfaceType in behaviorType.GetInterfaces())
        {
            if (!interfaceType.IsGenericType)
                continue;

            var definition = interfaceType.GetGenericTypeDefinition();

            if (definition == typeof(ICommandPipelineBehavior<>))
            {
                services.AddCommandBehavior(behaviorType);
                registered = true;
            }
            else if (definition == typeof(ICommandPipelineBehavior<,>))
            {
                services.AddCommandResultBehavior(behaviorType);
                registered = true;
            }
            else if (definition == typeof(IQueryPipelineBehavior<,>))
            {
                services.AddQueryBehavior(behaviorType);
                registered = true;
            }
        }

        if (!registered)
        {
            throw new ArgumentException(
                $"Behavior type {behaviorType.Name} must implement one of the pipeline behavior interfaces.",
                nameof(behaviorType));
        }

        return services;
    }

    /// <summary>
    /// Adds an open-generic behavior for commands without a result. Registering the same
    /// behavior type twice throws an <see cref="InvalidOperationException"/>.
    /// </summary>
    public static IServiceCollection AddCommandBehavior(
        this IServiceCollection services,
        Type behaviorType)
    {
        AddOpenGenericScoped(services, typeof(ICommandPipelineBehavior<>), behaviorType);
        return services;
    }

    /// <summary>
    /// Adds an open-generic behavior for commands with a result. Registering the same
    /// behavior type twice throws an <see cref="InvalidOperationException"/>.
    /// </summary>
    public static IServiceCollection AddCommandResultBehavior(
        this IServiceCollection services,
        Type behaviorType)
    {
        AddOpenGenericScoped(services, typeof(ICommandPipelineBehavior<,>), behaviorType);
        return services;
    }

    /// <summary>
    /// Adds an open-generic behavior for queries. Registering the same behavior type twice
    /// throws an <see cref="InvalidOperationException"/>.
    /// </summary>
    public static IServiceCollection AddQueryBehavior(
        this IServiceCollection services,
        Type behaviorType)
    {
        AddOpenGenericScoped(services, typeof(IQueryPipelineBehavior<,>), behaviorType);
        return services;
    }

    /// <summary>
    /// Adds the built-in logging pipeline behaviors for commands and queries.
    /// </summary>
    public static IServiceCollection AddLoggingBehavior(this IServiceCollection services)
    {
        services.AddCommandBehavior(typeof(LoggingCommandPipelineBehavior<>));
        services.AddCommandResultBehavior(typeof(LoggingCommandPipelineBehavior<,>));
        services.AddQueryBehavior(typeof(LoggingQueryPipelineBehavior<,>));

        return services;
    }

    /// <summary>
    /// Adds logging pipeline behaviors for commands and queries.
    /// When an argument is <see langword="null"/>, the built-in logging behavior is used.
    /// </summary>
    [Obsolete(
        "Use the parameterless AddLoggingBehavior() or AddCqrs(options => options.AddOpenBehavior(...)) instead. " +
        "The Type parameters will be removed in version 2.0.")]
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
    /// Adds the built-in metrics pipeline behaviors for commands and queries and enables the
    /// <see cref="CqrsMetrics"/> implementation unless a custom <see cref="ICqrsMetrics"/>
    /// was already registered.
    /// </summary>
    public static IServiceCollection AddMetricsBehavior(this IServiceCollection services)
    {
        return AddMetricsBehaviorsCore(
            services,
            typeof(MetricsCommandPipelineBehavior<>),
            typeof(MetricsCommandPipelineBehavior<,>),
            typeof(MetricsQueryPipelineBehavior<,>));
    }

    /// <summary>
    /// Adds metrics pipeline behaviors for commands and queries and enables the built-in
    /// <see cref="CqrsMetrics"/> implementation unless a custom <see cref="ICqrsMetrics"/>
    /// was already registered. When an argument is <see langword="null"/>, the built-in
    /// metrics behavior is used.
    /// </summary>
    [Obsolete(
        "Use the parameterless AddMetricsBehavior() or AddCqrs(options => options.AddOpenBehavior(...)) instead. " +
        "The Type parameters will be removed in version 2.0.")]
    public static IServiceCollection AddMetricsBehavior(
        this IServiceCollection services,
        Type? commandBehaviorType = null,
        Type? commandResultBehaviorType = null,
        Type? queryBehaviorType = null)
    {
        return AddMetricsBehaviorsCore(
            services,
            commandBehaviorType ?? typeof(MetricsCommandPipelineBehavior<>),
            commandResultBehaviorType ?? typeof(MetricsCommandPipelineBehavior<,>),
            queryBehaviorType ?? typeof(MetricsQueryPipelineBehavior<,>));
    }

    private static IServiceCollection AddMetricsBehaviorsCore(
        IServiceCollection services,
        Type commandBehaviorType,
        Type commandResultBehaviorType,
        Type queryBehaviorType)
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

        services.AddCommandBehavior(commandBehaviorType);
        services.AddCommandResultBehavior(commandResultBehaviorType);
        services.AddQueryBehavior(queryBehaviorType);

        return services;
    }

    /// <summary>
    /// Adds tracing pipeline behaviors that create an <see cref="System.Diagnostics.Activity"/>
    /// span per operation via <see cref="CqrsDiagnostics.ActivitySource"/>.
    /// </summary>
    public static IServiceCollection AddTracingBehavior(this IServiceCollection services)
    {
        services.AddCommandBehavior(typeof(TracingCommandPipelineBehavior<>));
        services.AddCommandResultBehavior(typeof(TracingCommandPipelineBehavior<,>));
        services.AddQueryBehavior(typeof(TracingQueryPipelineBehavior<,>));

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
        services.Add(new ServiceDescriptor(
            typeof(ICommandHandler<TCommand>),
            typeof(THandler),
            GetHandlerLifetime(services)));
        GetRegistry(services)?.Add(typeof(TCommand), typeof(ICommandHandler<TCommand>));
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
        services.Add(new ServiceDescriptor(
            typeof(ICommandHandler<TCommand, TResult>),
            typeof(THandler),
            GetHandlerLifetime(services)));
        GetRegistry(services)?.Add(typeof(TCommand), typeof(ICommandHandler<TCommand, TResult>));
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
        services.Add(new ServiceDescriptor(
            typeof(IQueryHandler<TQuery, TResult>),
            typeof(THandler),
            GetHandlerLifetime(services)));
        GetRegistry(services)?.Add(typeof(TQuery), typeof(IQueryHandler<TQuery, TResult>));
        return services;
    }

    private static ServiceLifetime GetHandlerLifetime(IServiceCollection services)
    {
        return services.LastOrDefault(descriptor => descriptor.ServiceType == typeof(CqrsOptions))
                   ?.ImplementationInstance is CqrsOptions options
            ? options.HandlerLifetime
            : ServiceLifetime.Scoped;
    }

    private static CqrsRequestRegistry? GetRegistry(IServiceCollection services)
    {
        return services.LastOrDefault(descriptor => descriptor.ServiceType == typeof(CqrsRequestRegistry))
            ?.ImplementationInstance as CqrsRequestRegistry;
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

        if (services.Any(descriptor =>
                descriptor.ServiceType == serviceType && descriptor.ImplementationType == implementationType))
        {
            throw new InvalidOperationException(
                $"Behavior type {implementationType.FullName} is already registered for {serviceType.FullName}. " +
                "Each behavior executes once per registration; remove the duplicate registration.");
        }

        services.AddScoped(serviceType, implementationType);
    }
}
