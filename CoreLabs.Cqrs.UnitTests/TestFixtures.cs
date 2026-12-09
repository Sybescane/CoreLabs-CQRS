namespace CoreLabs.Cqrs.UnitTests;

public sealed class TestRecorder
{
    public List<string> Events { get; } = [];
}

public sealed class TestCqrsMetrics : ICqrsMetrics
{
    public List<CqrsMetricsContext> Records { get; } = [];

    public void Record(CqrsMetricsContext context)
    {
        Records.Add(context);
    }
}

public sealed record TestCommand(string Value) : ICommand;

public sealed class TestCommandHandler(TestRecorder recorder) : ICommandHandler<TestCommand>
{
    public Task Handle(TestCommand command, CancellationToken ct = default)
    {
        recorder.Events.Add($"Handler:{command.Value}");
        return Task.CompletedTask;
    }
}

public sealed record CreateThingCommand : ICommand<Guid>;

public sealed class CreateThingCommandHandler(TestRecorder recorder)
    : ICommandHandler<CreateThingCommand, Guid>
{
    public static readonly Guid Result = Guid.Parse("fe16aade-3894-4053-bcc5-f9f3f2eb3b4f");

    public Task<Guid> Handle(CreateThingCommand command, CancellationToken ct = default)
    {
        recorder.Events.Add("ResultHandler");
        return Task.FromResult(Result);
    }
}

public sealed record GetNameQuery : IQuery<string>;

public sealed class GetNameQueryHandler(TestRecorder recorder) : IQueryHandler<GetNameQuery, string>
{
    public Task<string> Handle(GetNameQuery query, CancellationToken ct = default)
    {
        recorder.Events.Add("QueryHandler");
        return Task.FromResult("test");
    }
}

public sealed record FailingCommand : ICommand;

public sealed class FailingCommandHandler : ICommandHandler<FailingCommand>
{
    public Task Handle(FailingCommand command, CancellationToken ct = default)
    {
        throw new InvalidOperationException("Failed");
    }
}

public record CancellationCommand(CancellationToken ExpectedToken) : ICommand;

public sealed class CancellationRecordingHandler(TestRecorder recorder) : ICommandHandler<CancellationCommand>
{
    public Task Handle(CancellationCommand command, CancellationToken ct = default)
    {
        if (ct == command.ExpectedToken)
            recorder.Events.Add("HandlerTokenMatches");

        return Task.CompletedTask;
    }
}

public sealed class FirstBehavior<TCommand>(TestRecorder recorder) : ICommandPipelineBehavior<TCommand>
    where TCommand : ICommand
{
    public async Task Handle(TCommand command, CommandHandlerDelegate next, CancellationToken ct)
    {
        recorder.Events.Add("First.Before");
        await next(ct);
        recorder.Events.Add("First.After");
    }
}

public sealed class SecondBehavior<TCommand>(TestRecorder recorder) : ICommandPipelineBehavior<TCommand>
    where TCommand : ICommand
{
    public async Task Handle(TCommand command, CommandHandlerDelegate next, CancellationToken ct)
    {
        recorder.Events.Add("Second.Before");
        await next(ct);
        recorder.Events.Add("Second.After");
    }
}

public sealed class StopBehavior<TCommand>(TestRecorder recorder) : ICommandPipelineBehavior<TCommand>
    where TCommand : ICommand
{
    public Task Handle(TCommand command, CommandHandlerDelegate next, CancellationToken ct)
    {
        recorder.Events.Add("Stopped");
        return Task.CompletedTask;
    }
}

public sealed class ExceptionRecordingBehavior<TCommand>(TestRecorder recorder)
    : ICommandPipelineBehavior<TCommand>
    where TCommand : ICommand
{
    public async Task Handle(TCommand command, CommandHandlerDelegate next, CancellationToken ct)
    {
        try
        {
            await next(ct);
        }
        catch (Exception ex)
        {
            recorder.Events.Add($"Exception:{ex.GetType().Name}");
            throw;
        }
    }
}

public sealed class CancellationRecordingBehavior<TCommand>(TestRecorder recorder)
    : ICommandPipelineBehavior<TCommand>
    where TCommand : CancellationCommand
{
    public Task Handle(TCommand command, CommandHandlerDelegate next, CancellationToken ct)
    {
        if (ct == command.ExpectedToken)
            recorder.Events.Add("BehaviorTokenMatches");

        return next(ct);
    }
}

public sealed class FirstResultBehavior<TCommand, TResult>(TestRecorder recorder)
    : ICommandPipelineBehavior<TCommand, TResult>
    where TCommand : ICommand<TResult>
{
    public async Task<TResult> Handle(
        TCommand command,
        CommandHandlerDelegate<TResult> next,
        CancellationToken ct)
    {
        recorder.Events.Add("FirstResult.Before");
        var result = await next(ct);
        recorder.Events.Add("FirstResult.After");
        return result;
    }
}

public sealed class SecondResultBehavior<TCommand, TResult>(TestRecorder recorder)
    : ICommandPipelineBehavior<TCommand, TResult>
    where TCommand : ICommand<TResult>
{
    public async Task<TResult> Handle(
        TCommand command,
        CommandHandlerDelegate<TResult> next,
        CancellationToken ct)
    {
        recorder.Events.Add("SecondResult.Before");
        var result = await next(ct);
        recorder.Events.Add("SecondResult.After");
        return result;
    }
}

public sealed class FirstQueryBehavior<TQuery, TResult>(TestRecorder recorder)
    : IQueryPipelineBehavior<TQuery, TResult>
    where TQuery : IQuery<TResult>
{
    public async Task<TResult> Handle(
        TQuery query,
        QueryHandlerDelegate<TResult> next,
        CancellationToken ct)
    {
        recorder.Events.Add("FirstQuery.Before");
        var result = await next(ct);
        recorder.Events.Add("FirstQuery.After");
        return result;
    }
}

public sealed class SecondQueryBehavior<TQuery, TResult>(TestRecorder recorder)
    : IQueryPipelineBehavior<TQuery, TResult>
    where TQuery : IQuery<TResult>
{
    public async Task<TResult> Handle(
        TQuery query,
        QueryHandlerDelegate<TResult> next,
        CancellationToken ct)
    {
        recorder.Events.Add("SecondQuery.Before");
        var result = await next(ct);
        recorder.Events.Add("SecondQuery.After");
        return result;
    }
}

public sealed class CustomLoggingBehavior<TCommand> : ICommandPipelineBehavior<TCommand>
    where TCommand : ICommand
{
    public Task Handle(TCommand command, CommandHandlerDelegate next, CancellationToken ct)
        => next(ct);
}

public sealed class NotACommandBehavior<TCommand>
    where TCommand : ICommand;

public sealed record OrphanQuery : IQuery<string>;
