using ArielEspinoza.Results;

using Microsoft.Extensions.DependencyInjection;

namespace ArielEspinoza.Cqrs.Behaviors.Tests;

public sealed class AddBehaviorTests
{
    public sealed class NotABehavior;

    public sealed class NotAGenericBehavior<T>;

    public sealed class InvalidThreeParamBehavior<T1, T2, T3>;

    // MS DI cannot map IPipelineBehavior<,> to a type with a single generic parameter.
    public sealed class StringOnlyBehavior<TRequest> : IPipelineBehavior<TRequest, string>
    {
        public Task<Result<string>> HandleAsync(TRequest request, PipelineNextHandler<string> nextHandler, CancellationToken ct)
            => nextHandler();
    }

    public abstract class AbstractBehavior<TRequest> : IPipelineBehavior<TRequest>
    {
        public abstract Task<Result> HandleAsync(TRequest request, PipelineNextHandler nextHandler, CancellationToken ct);
    }

    public sealed record Ping : ICommand;

    public sealed class ClosedPingBehavior : IPipelineBehavior<Ping>
    {
        public Task<Result> HandleAsync(Ping request, PipelineNextHandler nextHandler, CancellationToken ct)
            => nextHandler();
    }

    [Fact]
    public void AddCqrsBehavior_WhenTypeDoesNotImplementBehavior_ShouldThrowArgumentException()
    {
        var services = new ServiceCollection();

        Assert.Throws<ArgumentException>(() => services.AddCqrsBehavior(typeof(NotABehavior)));
    }

    [Fact]
    public void AddCqrsBehavior_WhenOpenGenericHasInvalidParameterCount_ShouldThrowArgumentException()
    {
        var services = new ServiceCollection();

        Assert.Throws<ArgumentException>(() => services.AddCqrsBehavior(typeof(InvalidThreeParamBehavior<,,>)));
    }

    [Fact]
    public void AddCqrsBehavior_WhenOpenGenericDoesNotImplementBehavior_ShouldThrowArgumentException()
    {
        var services = new ServiceCollection();

        Assert.Throws<ArgumentException>(() => services.AddCqrsBehavior(typeof(NotAGenericBehavior<>)));
        Assert.Empty(services);
    }

    [Fact]
    public void AddCqrsBehavior_WhenGenericParametersDoNotMapToTheInterface_ShouldThrowArgumentException()
    {
        var services = new ServiceCollection();

        var ex = Assert.Throws<ArgumentException>(() => services.AddCqrsBehavior(typeof(StringOnlyBehavior<>)));

        Assert.Contains("generic parameters", ex.Message);
        Assert.Empty(services);
    }

    [Fact]
    public void AddCqrsBehavior_WhenTypeIsAbstract_ShouldThrowArgumentException()
    {
        var services = new ServiceCollection();

        Assert.Throws<ArgumentException>(() => services.AddCqrsBehavior(typeof(AbstractBehavior<>)));
    }

    [Fact]
    public void AddCqrsBehavior_ShouldRegisterClosedBehaviorsByTheirInterfaces()
    {
        var services = new ServiceCollection();

        services.AddCqrsBehavior(typeof(ClosedPingBehavior));

        var descriptor = Assert.Single(services);
        Assert.Equal(typeof(IPipelineBehavior<Ping>), descriptor.ServiceType);
        Assert.Equal(typeof(ClosedPingBehavior), descriptor.ImplementationType);
    }

    [Fact]
    public void AddCqrsBehavior_ShouldRejectNullArguments()
    {
        Assert.Throws<ArgumentNullException>(() => ((IServiceCollection)null!).AddCqrsBehavior(typeof(ClosedPingBehavior)));
        Assert.Throws<ArgumentNullException>(() => new ServiceCollection().AddCqrsBehavior(null!));
    }
}