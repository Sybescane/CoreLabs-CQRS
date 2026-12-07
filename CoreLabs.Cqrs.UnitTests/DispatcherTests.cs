using Microsoft.Extensions.DependencyInjection;

namespace CoreLabs.Cqrs.UnitTests;

public sealed class DispatcherTests
{
    [Fact]
    public async Task Send_Command_InvokesRegisteredHandler()
    {
        var services = CreateServices();
        services.AddCommandHandler<TestCommand, TestCommandHandler>();

        using var provider = services.BuildServiceProvider();

        await provider.GetRequiredService<IDispatcher>()
            .Send(new TestCommand("abc"));

        var recorder = provider.GetRequiredService<TestRecorder>();
        Assert.Equal(["Handler:abc"], recorder.Events);
    }

    [Fact]
    public async Task Send_GenericCommand_InvokesRegisteredHandler()
    {
        var services = CreateServices();
        services.AddCommandHandler<TestCommand, TestCommandHandler>();

        using var provider = services.BuildServiceProvider();

        await provider.GetRequiredService<IDispatcher>()
            .Send<TestCommand>(new TestCommand("abc"));

        var recorder = provider.GetRequiredService<TestRecorder>();
        Assert.Equal(["Handler:abc"], recorder.Events);
    }

    [Fact]
    public async Task Send_CommandWithResult_ReturnsHandlerResult()
    {
        var services = CreateServices();
        services.AddCommandHandler<CreateThingCommand, Guid, CreateThingCommandHandler>();

        using var provider = services.BuildServiceProvider();

        var result = await provider.GetRequiredService<IDispatcher>()
            .Send(new CreateThingCommand());

        Assert.Equal(CreateThingCommandHandler.Result, result);
    }

    [Fact]
    public async Task Query_ReturnsHandlerResult()
    {
        var services = CreateServices();
        services.AddQueryHandler<GetNameQuery, string, GetNameQueryHandler>();

        using var provider = services.BuildServiceProvider();

        var result = await provider.GetRequiredService<IDispatcher>()
            .Query(new GetNameQuery());

        Assert.Equal("test", result);
    }

    [Fact]
    public async Task Send_Command_WhenHandlerThrows_PropagatesException()
    {
        var services = CreateServices();
        services.AddCommandHandler<FailingCommand, FailingCommandHandler>();

        using var provider = services.BuildServiceProvider();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => provider.GetRequiredService<IDispatcher>().Send(new FailingCommand()));
    }

    [Fact]
    public async Task Send_Command_ForwardsCancellationToken()
    {
        using var cts = new CancellationTokenSource();
        var services = CreateServices();
        services.AddCommandBehavior(typeof(CancellationRecordingBehavior<>));
        services.AddCommandHandler<CancellationCommand, CancellationRecordingHandler>();

        using var provider = services.BuildServiceProvider();

        await provider.GetRequiredService<IDispatcher>()
            .Send(new CancellationCommand(cts.Token), cts.Token);

        var recorder = provider.GetRequiredService<TestRecorder>();
        Assert.Equal(["BehaviorTokenMatches", "HandlerTokenMatches"], recorder.Events);
    }

    [Fact]
    public async Task Send_NonGenericCommand_InvokesRegisteredHandlerTwice()
    {
        var services = CreateServices();
        services.AddCommandHandler<TestCommand, TestCommandHandler>();

        using var provider = services.BuildServiceProvider();

        var dispatcher = provider.GetRequiredService<IDispatcher>();
        ICommand command = new TestCommand("abc");

        await dispatcher.Send(command);
        await dispatcher.Send(command);

        var recorder = provider.GetRequiredService<TestRecorder>();
        Assert.Equal(["Handler:abc", "Handler:abc"], recorder.Events);
    }

    [Fact]
    public async Task Send_NonGenericCommandWithResult_ReturnsHandlerResult()
    {
        var services = CreateServices();
        services.AddCommandHandler<CreateThingCommand, Guid, CreateThingCommandHandler>();

        using var provider = services.BuildServiceProvider();

        ICommand<Guid> command = new CreateThingCommand();
        var result = await provider.GetRequiredService<IDispatcher>().Send(command);

        Assert.Equal(CreateThingCommandHandler.Result, result);
    }

    [Fact]
    public async Task Query_NonGenericQuery_ReturnsHandlerResult()
    {
        var services = CreateServices();
        services.AddQueryHandler<GetNameQuery, string, GetNameQueryHandler>();

        using var provider = services.BuildServiceProvider();

        IQuery<string> query = new GetNameQuery();
        var result = await provider.GetRequiredService<IDispatcher>().Query(query);

        Assert.Equal("test", result);
    }

    private static ServiceCollection CreateServices()
    {
        var services = new ServiceCollection();
        services.AddSingleton<TestRecorder>();
        services.AddCqrs();

        return services;
    }
}
