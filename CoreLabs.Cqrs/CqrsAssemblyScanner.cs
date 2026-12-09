using System.Reflection;
using Microsoft.Extensions.DependencyInjection;

namespace CoreLabs.Cqrs;

internal static class CqrsAssemblyScanner
{
    public static void RegisterHandlers(
        IServiceCollection services,
        IEnumerable<Assembly> assemblies,
        ServiceLifetime lifetime,
        CqrsRequestRegistry registry)
    {
        foreach (var assembly in assemblies)
        {
            foreach (var type in assembly.DefinedTypes)
            {
                if (!type.IsClass || type.IsAbstract || type.IsGenericTypeDefinition)
                    continue;

                if (!type.IsPublic && !type.IsNestedPublic)
                    continue;

                RegisterHandlerInterfaces(services, type, lifetime);
                RecordRequestTypes(type, registry);
            }
        }
    }

    private static void RegisterHandlerInterfaces(
        IServiceCollection services,
        TypeInfo handlerType,
        ServiceLifetime lifetime)
    {
        foreach (var interfaceType in handlerType.ImplementedInterfaces)
        {
            if (!interfaceType.IsGenericType)
                continue;

            var definition = interfaceType.GetGenericTypeDefinition();
            if (definition != typeof(ICommandHandler<>)
                && definition != typeof(ICommandHandler<,>)
                && definition != typeof(IQueryHandler<,>))
            {
                continue;
            }

            if (services.Any(descriptor => descriptor.ServiceType == interfaceType))
            {
                if (services.Any(descriptor =>
                        descriptor.ServiceType == interfaceType
                        && descriptor.ImplementationType == handlerType.AsType()))
                {
                    continue;
                }

                throw new InvalidOperationException(
                    $"Multiple handlers are registered for {interfaceType.FullName}: " +
                    $"{handlerType.FullName} conflicts with an existing registration. " +
                    "Each command or query must have exactly one handler.");
            }

            services.Add(new ServiceDescriptor(interfaceType, handlerType.AsType(), lifetime));
        }
    }

    private static void RecordRequestTypes(TypeInfo requestType, CqrsRequestRegistry registry)
    {
        foreach (var interfaceType in requestType.ImplementedInterfaces)
        {
            if (interfaceType == typeof(ICommand))
            {
                registry.Add(requestType.AsType(), typeof(ICommandHandler<>).MakeGenericType(requestType.AsType()));
            }
            else if (interfaceType.IsGenericType
                     && interfaceType.GetGenericTypeDefinition() == typeof(ICommand<>))
            {
                registry.Add(
                    requestType.AsType(),
                    typeof(ICommandHandler<,>).MakeGenericType(
                        requestType.AsType(),
                        interfaceType.GetGenericArguments()[0]));
            }
            else if (interfaceType.IsGenericType
                     && interfaceType.GetGenericTypeDefinition() == typeof(IQuery<>))
            {
                registry.Add(
                    requestType.AsType(),
                    typeof(IQueryHandler<,>).MakeGenericType(
                        requestType.AsType(),
                        interfaceType.GetGenericArguments()[0]));
            }
        }
    }
}
