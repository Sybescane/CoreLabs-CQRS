using Microsoft.Extensions.DependencyInjection;

namespace CoreLabs.Cqrs;

/// <summary>
/// Startup validation for CQRS handler registrations.
/// </summary>
public static class CqrsValidationExtensions
{
    /// <summary>
    /// Verifies that every command and query discovered during registration has exactly one
    /// registered handler. Call once at application startup:
    /// <c>app.Services.ValidateCqrsHandlers();</c>.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// Thrown when a request has no handler or more than one handler, with all violations
    /// listed in the message.
    /// </exception>
    public static IServiceProvider ValidateCqrsHandlers(this IServiceProvider provider)
    {
        ArgumentNullException.ThrowIfNull(provider);

        var registry = provider.GetService<CqrsRequestRegistry>()
                       ?? throw new InvalidOperationException(
                           "CQRS services are not registered. Call services.AddCqrs() first.");

        var errors = new List<string>();
        using var scope = provider.CreateScope();

        foreach (var request in registry.Requests)
        {
            var handlerCount = scope.ServiceProvider.GetServices(request.HandlerServiceType).Count();

            if (handlerCount == 0)
            {
                errors.Add($"No handler is registered for {request.RequestType.FullName}.");
            }
            else if (handlerCount > 1)
            {
                errors.Add(
                    $"{handlerCount} handlers are registered for {request.RequestType.FullName}; exactly one is required.");
            }
        }

        if (errors.Count > 0)
        {
            throw new InvalidOperationException(
                "CQRS handler validation failed:"
                + Environment.NewLine
                + string.Join(Environment.NewLine, errors));
        }

        return provider;
    }
}
