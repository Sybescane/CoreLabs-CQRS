using Microsoft.Extensions.DependencyInjection;

namespace CoreLabs.Cqrs.UnitTests;

public sealed class PipelineBehaviorTests
{
    [Fact]
    public async Task Send_Command_ExecutesBehaviorsInRegistrationOrder()
    {
        var services = CreateServices();
        services.AddCommandBehavior(typeof(FirstBehavior<>));
        services.AddCommandBehavior(typeof(SecondBehavior<>));
        services.AddCommandHandler<TestCommand, TestCommandHandler>();

        using var provider = services.BuildServiceProvider();

        await provider.GetRequiredService<IDispatcher>()
            .Send(new TestCommand("abc"));

        var recorder = provider.GetRequiredService<TestRecorder>();

        Assert.Equal(
        [
            "First.Before",
            "Second.Before",
            "Handler:abc",
            "Second.After",
            "First.After"
        ], recorder.Events);
    }

    [Fact]
    public async Task Send_Command_BehaviorCanShortCircuitHandler()
    {
        var services = CreateServices();
        services.AddCommandBehavior(typeof(StopBehavior<>));
        services.AddCommandHandler<TestCommand, TestCommandHandler>();

        using var provider = services.BuildServiceProvider();

        await provider.GetRequiredService<IDispatcher>()
            .Send(new TestCommand("abc"));

        var recorder = provider.GetRequiredService<TestRecorder>();
        Assert.Equal(["Stopped"], recorder.Events);
    }

    [Fact]
    public async Task Send_Command_WhenHandlerThrows_BehaviorObservesFailure()
    {
        var services = CreateServices();
        services.AddCommandBehavior(typeof(ExceptionRecordingBehavior<>));
        services.AddCommandHandler<FailingCommand, FailingCommandHandler>();

        using var provider = services.BuildServiceProvider();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => provider.GetRequiredService<IDispatcher>().Send(new FailingCommand()));

        var recorder = provider.GetRequiredService<TestRecorder>();
        Assert.Equal(["Exception:InvalidOperationException"], recorder.Events);
    }

    [Fact]
    public async Task Send_CommandWithResult_ExecutesBehaviorsInRegistrationOrder()
    {
        var services = CreateServices();
        services.AddCommandResultBehavior(typeof(FirstResultBehavior<,>));
        services.AddCommandResultBehavior(typeof(SecondResultBehavior<,>));
        services.AddCommandHandler<CreateThingCommand, Guid, CreateThingCommandHandler>();

        using var provider = services.BuildServiceProvider();

        await provider.GetRequiredService<IDispatcher>()
            .Send(new CreateThingCommand());

        var recorder = provider.GetRequiredService<TestRecorder>();

        Assert.Equal(
        [
            "FirstResult.Before",
            "SecondResult.Before",
            "ResultHandler",
            "SecondResult.After",
            "FirstResult.After"
        ], recorder.Events);
    }

    [Fact]
    public async Task Query_ExecutesBehaviorsInRegistrationOrder()
    {
        var services = CreateServices();
        services.AddQueryBehavior(typeof(FirstQueryBehavior<,>));
        services.AddQueryBehavior(typeof(SecondQueryBehavior<,>));
        services.AddQueryHandler<GetNameQuery, string, GetNameQueryHandler>();

        using var provider = services.BuildServiceProvider();

        await provider.GetRequiredService<IDispatcher>()
            .Query(new GetNameQuery());

        var recorder = provider.GetRequiredService<TestRecorder>();

        Assert.Equal(
        [
            "FirstQuery.Before",
            "SecondQuery.Before",
            "QueryHandler",
            "SecondQuery.After",
            "FirstQuery.After"
        ], recorder.Events);
    }

    private static ServiceCollection CreateServices()
    {
        var services = new ServiceCollection();
        services.AddSingleton<TestRecorder>();
        services.AddCqrs();

        return services;
    }
}
