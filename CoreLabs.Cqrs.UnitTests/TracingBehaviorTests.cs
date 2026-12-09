using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;

namespace CoreLabs.Cqrs.UnitTests;

public sealed class TracingBehaviorTests : IDisposable
{
    private readonly ActivityListener _listener;
    private readonly List<Activity> _stopped = [];

    public TracingBehaviorTests()
    {
        _listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == CqrsDiagnostics.ActivitySourceName,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = activity => _stopped.Add(activity)
        };

        ActivitySource.AddActivityListener(_listener);
    }

    public void Dispose() => _listener.Dispose();

    [Fact]
    public async Task Send_Command_CreatesActivityWithTags()
    {
        var services = CreateServices();
        services.AddTracingBehavior();
        services.AddCommandHandler<TestCommand, TestCommandHandler>();

        using var provider = services.BuildServiceProvider();

        await provider.GetRequiredService<IDispatcher>().Send(new TestCommand("abc"));

        var activity = Assert.Single(_stopped);
        Assert.Equal($"Command {nameof(TestCommand)}", activity.DisplayName);
        Assert.Equal(ActivityStatusCode.Ok, activity.Status);
        Assert.Contains(activity.TagObjects, tag => tag is { Key: "cqrs.kind", Value: "Command" });
        Assert.Contains(activity.TagObjects, tag => tag is { Key: "cqrs.operation", Value: nameof(TestCommand) });
    }

    [Fact]
    public async Task Send_Command_WhenHandlerFails_MarksActivityAsError()
    {
        var services = CreateServices();
        services.AddTracingBehavior();
        services.AddCommandHandler<FailingCommand, FailingCommandHandler>();

        using var provider = services.BuildServiceProvider();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => provider.GetRequiredService<IDispatcher>().Send(new FailingCommand()));

        var activity = Assert.Single(_stopped);
        Assert.Equal(ActivityStatusCode.Error, activity.Status);
    }

    [Fact]
    public async Task Query_CreatesActivityWithResultTag()
    {
        var services = CreateServices();
        services.AddTracingBehavior();
        services.AddQueryHandler<GetNameQuery, string, GetNameQueryHandler>();

        using var provider = services.BuildServiceProvider();

        await provider.GetRequiredService<IDispatcher>().Query(new GetNameQuery());

        var activity = Assert.Single(_stopped);
        Assert.Equal($"Query {nameof(GetNameQuery)}", activity.DisplayName);
        Assert.Contains(activity.TagObjects, tag => tag is { Key: "cqrs.kind", Value: "Query" });
        Assert.Contains(activity.TagObjects, tag => tag is { Key: "cqrs.result", Value: "String" });
    }

    private static ServiceCollection CreateServices()
    {
        var services = new ServiceCollection();
        services.AddSingleton<TestRecorder>();
        services.AddCqrs();
        return services;
    }
}
