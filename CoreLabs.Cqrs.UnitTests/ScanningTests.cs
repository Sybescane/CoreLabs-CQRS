using Microsoft.Extensions.DependencyInjection;

namespace CoreLabs.Cqrs.UnitTests;

public sealed class ScanningTests
{
    [Fact]
    public async Task AddCqrs_WithAssemblyScanning_RegistersCommandHandlers()
    {
        var services = CreateServices();
        services.AddCqrs(options => options.RegisterHandlersFromAssemblyContaining<TestCommand>());

        using var provider = services.BuildServiceProvider();

        await provider.GetRequiredService<IDispatcher>().Send(new TestCommand("abc"));

        Assert.Equal(["Handler:abc"], provider.GetRequiredService<TestRecorder>().Events);
    }

    [Fact]
    public async Task AddCqrs_WithAssemblyScanning_RegistersQueryHandlers()
    {
        var services = CreateServices();
        services.AddCqrs(options => options.RegisterHandlersFromAssemblyContaining<TestCommand>());

        using var provider = services.BuildServiceProvider();

        var result = await provider.GetRequiredService<IDispatcher>().Query(new GetNameQuery());

        Assert.Equal("test", result);
    }

    [Fact]
    public void AddCqrs_WithAssemblyScanning_WhenSameHandlerAlreadyRegistered_SkipsDuplicate()
    {
        var services = CreateServices();
        services.AddCommandHandler<TestCommand, TestCommandHandler>();

        services.AddCqrs(options => options.RegisterHandlersFromAssemblyContaining<TestCommand>());

        var count = services.Count(descriptor => descriptor.ServiceType == typeof(ICommandHandler<TestCommand>));
        Assert.Equal(1, count);
    }

    [Fact]
    public void AddCqrs_WithAssemblyScanning_WhenConflictingHandlerRegistered_Throws()
    {
        var services = CreateServices();
        services.AddCommandHandler<TestCommand, PrivateAlternateTestCommandHandler>();

        Assert.Throws<InvalidOperationException>(
            () => services.AddCqrs(options => options.RegisterHandlersFromAssemblyContaining<TestCommand>()));
    }

    [Fact]
    public void AddCqrs_WithSingletonLifetime_RegistersHandlersAsSingleton()
    {
        var services = CreateServices();
        services.AddCqrs(options =>
        {
            options.HandlerLifetime = ServiceLifetime.Singleton;
            options.RegisterHandlersFromAssemblyContaining<TestCommand>();
        });

        var descriptor = services.First(d => d.ServiceType == typeof(ICommandHandler<TestCommand>));
        Assert.Equal(ServiceLifetime.Singleton, descriptor.Lifetime);
    }

    [Fact]
    public void AddCommandHandler_UsesLifetimeFromOptions()
    {
        var services = CreateServices();
        services.AddCqrs(options => options.HandlerLifetime = ServiceLifetime.Transient);
        services.AddCommandHandler<TestCommand, TestCommandHandler>();

        var descriptor = services.First(d => d.ServiceType == typeof(ICommandHandler<TestCommand>));
        Assert.Equal(ServiceLifetime.Transient, descriptor.Lifetime);
    }

    [Fact]
    public void AddOpenBehavior_InfersBehaviorKind()
    {
        var services = CreateServices();
        services.AddCqrs(options => options
            .AddOpenBehavior(typeof(FirstBehavior<>))
            .AddOpenBehavior(typeof(FirstResultBehavior<,>))
            .AddOpenBehavior(typeof(FirstQueryBehavior<,>)));

        using var provider = services.BuildServiceProvider();

        Assert.Contains(
            provider.GetServices<ICommandPipelineBehavior<TestCommand>>(),
            behavior => behavior is FirstBehavior<TestCommand>);
        Assert.Contains(
            provider.GetServices<ICommandPipelineBehavior<CreateThingCommand, Guid>>(),
            behavior => behavior is FirstResultBehavior<CreateThingCommand, Guid>);
        Assert.Contains(
            provider.GetServices<IQueryPipelineBehavior<GetNameQuery, string>>(),
            behavior => behavior is FirstQueryBehavior<GetNameQuery, string>);
    }

    [Fact]
    public void AddOpenBehavior_WhenTypeIsNotBehavior_Throws()
    {
        var services = new ServiceCollection();

        Assert.Throws<ArgumentException>(() => services.AddOpenBehavior(typeof(NotACommandBehavior<>)));
    }

    private static ServiceCollection CreateServices()
    {
        var services = new ServiceCollection();
        services.AddSingleton<TestRecorder>();
        return services;
    }

    private sealed class PrivateAlternateTestCommandHandler : ICommandHandler<TestCommand>
    {
        public Task Handle(TestCommand command, CancellationToken ct = default)
            => Task.CompletedTask;
    }
}
