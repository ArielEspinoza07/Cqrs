using System.Windows.Input;

using ArielEspinoza.Cqrs;
using ArielEspinoza.Results;

using Microsoft.Extensions.DependencyInjection;

namespace ArielEspinoza.Cqrs.Tests.Cqrs;

public sealed class AddCqrsTests
{
    public sealed record SampleCommand : ICommand;

    public sealed class SampleCommandHandler : ICommandHandler<SampleCommand>
    {
        public Task<Result> HandleAsync(SampleCommand command, CancellationToken ct)
            => Task.FromResult(Result.Success());
    }

    public abstract class AbstractCommandHandler : ICommandHandler<SampleCommand>
    {
        public abstract Task<Result> HandleAsync(SampleCommand command, CancellationToken ct);
    }

    [Fact]
    public void AddCqrs_WhenAssembliesIsEmpty_ShouldThrowArgumentException()
    {
        var services = new ServiceCollection();

        Assert.Throws<ArgumentException>(() => services.AddCqrs());
    }

    [Fact]
    public void AddCqrs_WhenAssembliesIsNull_ShouldThrowArgumentNullException()
    {
        var services = new ServiceCollection();

        Assert.Throws<ArgumentNullException>(() => services.AddCqrs(null!));
    }

    [Fact]
    public void AddCqrs_ShouldIgnoreAbstractClasses()
    {
        var services = new ServiceCollection();
        services.AddCqrs(typeof(AddCqrsTests).Assembly);

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        Assert.Null(scope.ServiceProvider.GetService<AbstractCommandHandler>());
    }

    [Fact]
    public void AddCqrs_ShouldRegisterInterfaceOnly_AndNotConcreteType()
    {
        var services = new ServiceCollection();
        services.AddCqrs(typeof(AddCqrsTests).Assembly);

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        var byInterface = scope.ServiceProvider.GetRequiredService<ICommandHandler<SampleCommand>>();

        Assert.NotNull(byInterface);
        Assert.IsType<SampleCommandHandler>(byInterface);
        Assert.Throws<InvalidOperationException>(() => scope.ServiceProvider.GetRequiredService<SampleCommandHandler>());
    }

    [Fact]
    public void AddCqrs_ShouldCreateDifferentInstances_AcrossDifferentScopes()
    {
        var services = new ServiceCollection();
        services.AddCqrs(typeof(AddCqrsTests).Assembly);

        using var provider = services.BuildServiceProvider();

        ICommandHandler<SampleCommand> handler1;
        ICommandHandler<SampleCommand> handler2;

        using (var scope1 = provider.CreateScope())
        {
            handler1 = scope1.ServiceProvider.GetRequiredService<ICommandHandler<SampleCommand>>();
        }

        using (var scope2 = provider.CreateScope())
        {
            handler2 = scope2.ServiceProvider.GetRequiredService<ICommandHandler<SampleCommand>>();
        }

        Assert.NotSame(handler1, handler2);
    }
}