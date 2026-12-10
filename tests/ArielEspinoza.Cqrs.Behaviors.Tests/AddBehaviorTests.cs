using Microsoft.Extensions.DependencyInjection;

namespace ArielEspinoza.Cqrs.Behaviors.Tests;

public sealed class AddBehaviorTests
{
    public sealed class NotABehavior;

    public sealed class InvalidThreeParamBehavior<T1, T2, T3>;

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
}