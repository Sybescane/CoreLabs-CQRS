using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Linq.Expressions;
using Microsoft.Extensions.DependencyInjection;

namespace CoreLabs.Cqrs;

/// <summary>
/// Default <see cref="IDispatcher"/> implementation that resolves handlers and
/// pipeline behaviors from the current <see cref="IServiceProvider"/>.
/// </summary>
public sealed class Dispatcher(IServiceProvider provider) : IDispatcher
{
    private static readonly ConcurrentDictionary<Type, Func<IServiceProvider, ICommandHandlerWrapper>>
        CommandFactories = new();

    private static readonly ConcurrentDictionary<Type, object> CommandResultFactories = new();

    private static readonly ConcurrentDictionary<Type, object> QueryFactories = new();

    private const string ReflectionDisclaimer =
        "Resolves the handler by runtime type via reflection. Use the generic overload for trimming/NativeAOT compatibility.";

    /// <inheritdoc />
    [RequiresUnreferencedCode(ReflectionDisclaimer)]
    [RequiresDynamicCode(ReflectionDisclaimer)]
    public Task Send(ICommand command, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var wrapper = CommandFactories
            .GetOrAdd(command.GetType(), CreateCommandFactory)
            .Invoke(provider);

        return wrapper.Handle(command, ct);
    }

    /// <inheritdoc />
    public Task Send<TCommand>(TCommand command, CancellationToken ct = default)
        where TCommand : ICommand
    {
        ArgumentNullException.ThrowIfNull(command);

        var handler = provider.GetRequiredService<ICommandHandler<TCommand>>();
        var behaviors = provider.GetServices<ICommandPipelineBehavior<TCommand>>();
        var wrapper = new CommandHandlerWrapper<TCommand>(handler, behaviors);

        return wrapper.Handle(command, ct);
    }

    /// <inheritdoc />
    [RequiresUnreferencedCode(ReflectionDisclaimer)]
    [RequiresDynamicCode(ReflectionDisclaimer)]
    public Task<TResult> Send<TResult>(ICommand<TResult> command, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var factory = (Func<IServiceProvider, ICommandHandlerWrapper<TResult>>)CommandResultFactories
            .GetOrAdd(command.GetType(), type => CreateCommandResultFactory<TResult>(type));

        return factory.Invoke(provider).Handle(command, ct);
    }

    /// <inheritdoc />
    [RequiresUnreferencedCode(ReflectionDisclaimer)]
    [RequiresDynamicCode(ReflectionDisclaimer)]
    public Task<TResult> Query<TResult>(IQuery<TResult> query, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var factory = (Func<IServiceProvider, IQueryHandlerWrapper<TResult>>)QueryFactories
            .GetOrAdd(query.GetType(), type => CreateQueryFactory<TResult>(type));

        return factory.Invoke(provider).Handle(query, ct);
    }

    // --- cached factory builders ---

    private static Func<IServiceProvider, ICommandHandlerWrapper> CreateCommandFactory(Type commandType)
    {
        var handlerType = typeof(ICommandHandler<>).MakeGenericType(commandType);
        var behaviorsType = typeof(IEnumerable<>).MakeGenericType(
            typeof(ICommandPipelineBehavior<>).MakeGenericType(commandType));
        var wrapperType = typeof(CommandHandlerWrapper<>).MakeGenericType(commandType);

        return CreateFactory<ICommandHandlerWrapper>(wrapperType, handlerType, behaviorsType);
    }

    private static Func<IServiceProvider, ICommandHandlerWrapper<TResult>> CreateCommandResultFactory<TResult>(
        Type commandType)
    {
        var handlerType = typeof(ICommandHandler<,>).MakeGenericType(commandType, typeof(TResult));
        var behaviorsType = typeof(IEnumerable<>).MakeGenericType(
            typeof(ICommandPipelineBehavior<,>).MakeGenericType(commandType, typeof(TResult)));
        var wrapperType = typeof(CommandHandlerWrapper<,>).MakeGenericType(commandType, typeof(TResult));

        return CreateFactory<ICommandHandlerWrapper<TResult>>(wrapperType, handlerType, behaviorsType);
    }

    private static Func<IServiceProvider, IQueryHandlerWrapper<TResult>> CreateQueryFactory<TResult>(Type queryType)
    {
        var handlerType = typeof(IQueryHandler<,>).MakeGenericType(queryType, typeof(TResult));
        var behaviorsType = typeof(IEnumerable<>).MakeGenericType(
            typeof(IQueryPipelineBehavior<,>).MakeGenericType(queryType, typeof(TResult)));
        var wrapperType = typeof(QueryHandlerWrapper<,>).MakeGenericType(queryType, typeof(TResult));

        return CreateFactory<IQueryHandlerWrapper<TResult>>(wrapperType, handlerType, behaviorsType);
    }

    private static Func<IServiceProvider, TWrapper> CreateFactory<TWrapper>(
        Type wrapperType,
        Type handlerType,
        Type behaviorsType)
    {
        var providerParameter = Expression.Parameter(typeof(IServiceProvider), "provider");
        var handler = ResolveService(providerParameter, handlerType);
        var behaviors = ResolveService(providerParameter, behaviorsType);

        var constructor = wrapperType.GetConstructors().Single();
        var body = Expression.Convert(
            Expression.New(constructor, handler, behaviors),
            typeof(TWrapper));

        return Expression
            .Lambda<Func<IServiceProvider, TWrapper>>(body, providerParameter)
            .Compile();
    }

    private static Expression ResolveService(Expression provider, Type serviceType)
    {
        var getRequiredService = typeof(ServiceProviderServiceExtensions).GetMethod(
            nameof(ServiceProviderServiceExtensions.GetRequiredService),
            [typeof(IServiceProvider), typeof(Type)])!;

        return Expression.Convert(
            Expression.Call(getRequiredService, provider, Expression.Constant(serviceType)),
            serviceType);
    }
}
