using Microsoft.Extensions.DependencyInjection;

namespace CoreLabs.Cqrs.UnitTests;

public sealed class ValidationTests
{
    [Fact]
    public void ValidateCqrsHandlers_WhenHandlerMissing_ThrowsWithRequestName()
    {
        var services = new ServiceCollection();
        services.AddSingleton<TestRecorder>();
        services.AddCqrs(options => options.RegisterHandlersFromAssemblyContaining<TestCommand>());

        using var provider = services.BuildServiceProvider();

        var exception = Assert.Throws<InvalidOperationException>(() => provider.ValidateCqrsHandlers());

        Assert.Contains(nameof(OrphanQuery), exception.Message);
    }

    [Fact]
    public void ValidateCqrsHandlers_WhenAllHandlersRegistered_Passes()
    {
        var services = new ServiceCollection();
        services.AddSingleton<TestRecorder>();
        services.AddCqrs();
        services.AddCommandHandler<TestCommand, TestCommandHandler>();
        services.AddQueryHandler<GetNameQuery, string, GetNameQueryHandler>();

        using var provider = services.BuildServiceProvider();

        provider.ValidateCqrsHandlers();
    }

    [Fact]
    public void ValidateCqrsHandlers_WhenCqrsNotRegistered_Throws()
    {
        using var provider = new ServiceCollection().BuildServiceProvider();

        Assert.Throws<InvalidOperationException>(() => provider.ValidateCqrsHandlers());
    }
}
