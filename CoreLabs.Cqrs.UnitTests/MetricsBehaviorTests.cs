using Microsoft.Extensions.DependencyInjection;

namespace CoreLabs.Cqrs.UnitTests;

public sealed class MetricsBehaviorTests
{
    [Fact]
    public async Task MetricsBehavior_RecordsSuccessfulCommand()
    {
        var services = CreateServices();
        services.AddMetricsBehavior();
        services.AddCommandHandler<TestCommand, TestCommandHandler>();

        using var provider = services.BuildServiceProvider();

        await provider.GetRequiredService<IDispatcher>()
            .Send(new TestCommand("abc"));

        var record = Assert.Single(provider.GetRequiredService<TestCqrsMetrics>().Records);

        Assert.Equal(CqrsOperationKind.Command, record.Kind);
        Assert.Equal(typeof(TestCommand), record.OperationType);
        Assert.Null(record.ResultType);
        Assert.True(record.Succeeded);
        Assert.Null(record.Exception);
    }

    [Fact]
    public async Task MetricsBehavior_RecordsFailedCommand()
    {
        var services = CreateServices();
        services.AddMetricsBehavior();
        services.AddCommandHandler<FailingCommand, FailingCommandHandler>();

        using var provider = services.BuildServiceProvider();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => provider.GetRequiredService<IDispatcher>().Send(new FailingCommand()));

        var record = Assert.Single(provider.GetRequiredService<TestCqrsMetrics>().Records);

        Assert.Equal(CqrsOperationKind.Command, record.Kind);
        Assert.Equal(typeof(FailingCommand), record.OperationType);
        Assert.False(record.Succeeded);
        Assert.IsType<InvalidOperationException>(record.Exception);
    }

    [Fact]
    public async Task MetricsBehavior_RecordsSuccessfulQuery()
    {
        var services = CreateServices();
        services.AddMetricsBehavior();
        services.AddQueryHandler<GetNameQuery, string, GetNameQueryHandler>();

        using var provider = services.BuildServiceProvider();

        await provider.GetRequiredService<IDispatcher>()
            .Query(new GetNameQuery());

        var record = Assert.Single(provider.GetRequiredService<TestCqrsMetrics>().Records);

        Assert.Equal(CqrsOperationKind.Query, record.Kind);
        Assert.Equal(typeof(GetNameQuery), record.OperationType);
        Assert.Equal(typeof(string), record.ResultType);
        Assert.True(record.Succeeded);
        Assert.Null(record.Exception);
    }

    private static ServiceCollection CreateServices()
    {
        var services = new ServiceCollection();
        services.AddSingleton<TestRecorder>();
        services.AddSingleton<TestCqrsMetrics>();
        services.AddSingleton<ICqrsMetrics>(sp => sp.GetRequiredService<TestCqrsMetrics>());
        services.AddCqrs();

        return services;
    }
}
