# CoreLabs.Cqrs

![CoreLabs.Cqrs logo](icon.png)

[![CI](https://github.com/Sybescane/CoreLabs-CQRS/actions/workflows/ci.yml/badge.svg)](https://github.com/Sybescane/CoreLabs-CQRS/actions/workflows/ci.yml)
[![Coverage](https://codecov.io/gh/Sybescane/CoreLabs-CQRS/branch/main/graph/badge.svg)](https://codecov.io/gh/Sybescane/CoreLabs-CQRS)
[![NuGet](https://img.shields.io/nuget/v/CoreLabs.Cqrs.svg)](https://www.nuget.org/packages/CoreLabs.Cqrs)

Lightweight in-process CQRS dispatcher (mediator) for .NET: commands, queries and pipeline behaviors
with optional logging and metrics. Built on `Microsoft.Extensions.DependencyInjection`
without external dependencies beyond the abstractions.

## Installation

```
dotnet add package CoreLabs.Cqrs
```

## Quick start

Define commands and queries by implementing the marker interfaces:

```csharp
public sealed record CreateOrderCommand(string ProductId) : ICommand<Guid>;

public sealed record GetOrderQuery(Guid OrderId) : IQuery<Order>;
```

Implement a handler and register it:

```csharp
public sealed class CreateOrderCommandHandler(IOrderStore store)
    : ICommandHandler<CreateOrderCommand, Guid>
{
    public Task<Guid> Handle(CreateOrderCommand command, CancellationToken ct = default)
        => store.Create(command.ProductId, ct);
}

services
    .AddCqrs()
    .AddCommandHandler<CreateOrderCommand, Guid, CreateOrderCommandHandler>()
    .AddQueryHandler<GetOrderQuery, Order, GetOrderQueryHandler>();
```

Dispatch through `IDispatcher`:

```csharp
var orderId = await dispatcher.Send(new CreateOrderCommand("sku-1"));
var order = await dispatcher.Query(new GetOrderQuery(orderId));
```

Each command or query must have exactly one handler; duplicate registrations throw
at registration time.

## Assembly scanning and options

Instead of registering handlers one by one, scan assemblies:

```csharp
services.AddCqrs(options =>
{
    options.RegisterHandlersFromAssemblyContaining<CreateOrderCommand>();
    options.HandlerLifetime = ServiceLifetime.Scoped; // default; Singleton and Transient also supported
    options.AddOpenBehavior(typeof(ValidationBehavior<>)); // kind inferred from the interface
});
```

To catch missing or duplicate handlers at startup instead of the first dispatch, validate
the container once during application start:

```csharp
var app = builder.Build();
app.Services.ValidateCqrsHandlers(); // throws listing every violation
```

## Pipeline behaviors

Behaviors wrap handler execution and run in registration order:

```csharp
public sealed class ValidationBehavior<TCommand>(IValidator<TCommand> validator)
    : ICommandPipelineBehavior<TCommand>
    where TCommand : ICommand
{
    public async Task Handle(TCommand command, CommandHandlerDelegate next, CancellationToken ct)
    {
        await validator.Validate(command, ct);
        await next(ct);
    }
}

services.AddCommandBehavior(typeof(ValidationBehavior<>));
```

Use `AddCommandResultBehavior` for commands with a result and `AddQueryBehavior` for queries.
Registering the same behavior type twice throws at registration time — a duplicate behavior
would otherwise run twice in the pipeline.

## Logging and metrics

Built-in behaviors can be enabled with one call each:

```csharp
services.AddLoggingBehavior(); // ILogger-based start/success/failure logs
services.AddMetricsBehavior(); // records into ICqrsMetrics
```

`AddMetricsBehavior` uses the built-in `CqrsMetrics` implementation (a `System.Diagnostics.Metrics`
counter `cqrs_operations_total` and histogram `cqrs_operation_duration_ms` under the meter
`CqrsMetrics.MeterName`) unless you registered your own `ICqrsMetrics` — custom implementations
are never replaced.

## Tracing

`AddTracingBehavior` creates an `Activity` span per operation with `cqrs.kind`,
`cqrs.operation` and `cqrs.result` tags. Hook it up to OpenTelemetry:

```csharp
services.AddTracingBehavior();

builder.Services.AddOpenTelemetry()
    .WithTracing(tracing => tracing.AddSource(CqrsDiagnostics.ActivitySourceName));
```

## Trimming and NativeAOT

The generic overload `Send<TCommand>(TCommand)` is compile-time typed and trimming-friendly. The runtime-typed overloads (`Send(ICommand)`, `Send<TResult>(ICommand<TResult>)`,
`Query<TResult>(IQuery<TResult>)`) construct wrapper types via reflection and are annotated
with `RequiresUnreferencedCode`/`RequiresDynamicCode`; prefer the generic overloads when
publishing with trimming or NativeAOT.

## License

MIT
