using Microsoft.Extensions.DependencyInjection;

namespace CoreLabs.Cqrs.UnitTests;

public sealed class CqrsRegistrationTests
{
    [Fact]
    public void AddCqrs_RegistersDispatcher()
    {
        var services = new ServiceCollection();

        services.AddCqrs();

        using var provider = services.BuildServiceProvider();

        Assert.NotNull(provider.GetRequiredService<IDispatcher>());
    }

    [Fact]
    public void AddLoggingBehavior_RegistersDefaultLoggingBehaviors()
    {
        var services = new ServiceCollection();

        services.AddLogging();
        services.AddCqrs();
        services.AddLoggingBehavior();

        using var provider = services.BuildServiceProvider();

        Assert.Contains(
            provider.GetServices<ICommandPipelineBehavior<TestCommand>>(),
            behavior => behavior is LoggingCommandPipelineBehavior<TestCommand>);
        Assert.Contains(
            provider.GetServices<ICommandPipelineBehavior<CreateThingCommand, Guid>>(),
            behavior => behavior is LoggingCommandPipelineBehavior<CreateThingCommand, Guid>);
        Assert.Contains(
            provider.GetServices<IQueryPipelineBehavior<GetNameQuery, string>>(),
            behavior => behavior is LoggingQueryPipelineBehavior<GetNameQuery, string>);
    }

    [Fact]
    public void AddLoggingBehavior_CanUseCustomCommandBehavior()
    {
        var services = new ServiceCollection();

        services.AddLogging();
        services.AddCqrs();
#pragma warning disable CS0618 // legacy overload kept functional until 2.0
        services.AddLoggingBehavior(commandBehaviorType: typeof(CustomLoggingBehavior<>));
#pragma warning restore CS0618

        using var provider = services.BuildServiceProvider();

        Assert.Contains(
            provider.GetServices<ICommandPipelineBehavior<TestCommand>>(),
            behavior => behavior is CustomLoggingBehavior<TestCommand>);
    }

    [Fact]
    public void AddCommandBehavior_WhenTypeDoesNotImplementBehavior_Throws()
    {
        var services = new ServiceCollection();

        var exception = Assert.Throws<ArgumentException>(
            () => services.AddCommandBehavior(typeof(NotACommandBehavior<>)));

        Assert.Contains("must implement", exception.Message);
    }

    [Fact]
    public void AddCommandHandler_WhenHandlerAlreadyRegistered_Throws()
    {
        var services = new ServiceCollection();

        services.AddCommandHandler<TestCommand, TestCommandHandler>();

        Assert.Throws<InvalidOperationException>(
            () => services.AddCommandHandler<TestCommand, TestCommandHandler>());
    }

    [Fact]
    public void AddQueryHandler_WhenHandlerAlreadyRegistered_Throws()
    {
        var services = new ServiceCollection();

        services.AddQueryHandler<GetNameQuery, string, GetNameQueryHandler>();

        Assert.Throws<InvalidOperationException>(
            () => services.AddQueryHandler<GetNameQuery, string, GetNameQueryHandler>());
    }

    [Fact]
    public void AddMetricsBehavior_WhenCustomMetricsRegisteredAsInstance_KeepsIt()
    {
        var metrics = new TestCqrsMetrics();
        var services = new ServiceCollection();
        services.AddSingleton<ICqrsMetrics>(metrics);

        services.AddCqrs();
        services.AddMetricsBehavior();

        using var provider = services.BuildServiceProvider();

        Assert.Same(metrics, provider.GetRequiredService<ICqrsMetrics>());
    }

    [Fact]
    public void AddMetricsBehavior_WhenCustomMetricsRegisteredAsFactory_KeepsIt()
    {
        var services = new ServiceCollection();
        services.AddSingleton<TestCqrsMetrics>();
        services.AddSingleton<ICqrsMetrics>(sp => sp.GetRequiredService<TestCqrsMetrics>());

        services.AddCqrs();
        services.AddMetricsBehavior();

        using var provider = services.BuildServiceProvider();

        Assert.IsType<TestCqrsMetrics>(provider.GetRequiredService<ICqrsMetrics>());
    }

    [Fact]
    public void AddMetricsBehavior_WhenNoCustomMetrics_UsesBuiltInCqrsMetrics()
    {
        var services = new ServiceCollection();
        services.AddCqrs();

        services.AddMetricsBehavior();

        using var provider = services.BuildServiceProvider();

        Assert.IsType<CqrsMetrics>(provider.GetRequiredService<ICqrsMetrics>());
    }

    [Fact]
    public void AddCommandBehavior_WhenSameBehaviorAlreadyRegistered_Throws()
    {
        var services = new ServiceCollection();

        services.AddCommandBehavior(typeof(FirstBehavior<>));

        Assert.Throws<InvalidOperationException>(
            () => services.AddCommandBehavior(typeof(FirstBehavior<>)));
    }

    [Fact]
    public void AddCommandBehavior_WhenDifferentBehaviorRegistered_AllowsBoth()
    {
        var services = new ServiceCollection();

        services.AddCommandBehavior(typeof(FirstBehavior<>));
        services.AddCommandBehavior(typeof(SecondBehavior<>));

        Assert.Equal(
            2,
            services.Count(descriptor => descriptor.ServiceType == typeof(ICommandPipelineBehavior<>)));
    }

    [Fact]
    public void AddQueryBehavior_WhenSameBehaviorAlreadyRegistered_Throws()
    {
        var services = new ServiceCollection();

        services.AddQueryBehavior(typeof(FirstQueryBehavior<,>));

        Assert.Throws<InvalidOperationException>(
            () => services.AddQueryBehavior(typeof(FirstQueryBehavior<,>)));
    }

    [Fact]
    public void AddOpenBehavior_WhenSameBehaviorAlreadyRegistered_Throws()
    {
        var services = new ServiceCollection();

        services.AddOpenBehavior(typeof(FirstBehavior<>));

        Assert.Throws<InvalidOperationException>(
            () => services.AddOpenBehavior(typeof(FirstBehavior<>)));
    }

    [Fact]
    public void AddCqrs_WhenOptionsBehaviorDuplicatesManualRegistration_Throws()
    {
        var services = new ServiceCollection();
        services.AddCommandBehavior(typeof(FirstBehavior<>));

        Assert.Throws<InvalidOperationException>(
            () => services.AddCqrs(options => options.AddOpenBehavior(typeof(FirstBehavior<>))));
    }

    [Fact]
    public void AddLoggingBehavior_WhenCalledTwice_Throws()
    {
        var services = new ServiceCollection();
        services.AddLoggingBehavior();

        Assert.Throws<InvalidOperationException>(() => services.AddLoggingBehavior());
    }
}
