using System.Reflection;
using System.Reflection.Emit;

using ArielEspinoza.Results;

using Microsoft.Extensions.DependencyInjection;

namespace ArielEspinoza.Cqrs.Tests;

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

    [Fact]
    public void AddCqrs_WhenScannedTwice_ShouldRegisterEachHandlerOnce()
    {
        var services = new ServiceCollection();

        services.AddCqrs(typeof(AddCqrsTests).Assembly);
        services.AddCqrs(typeof(AddCqrsTests).Assembly);

        Assert.Single(services, d => d.ServiceType == typeof(ICommandHandler<SampleCommand>));
    }

    [Fact]
    public void AddCqrs_WhenCommandAlreadyHasAnotherHandler_ShouldThrowInvalidOperationException()
    {
        var services = new ServiceCollection();
        var otherHandler = EmitHandler(typeof(ICommandHandler<SampleCommand>));
        services.AddScoped(typeof(ICommandHandler<SampleCommand>), otherHandler);

        var exception = Assert.Throws<InvalidOperationException>(() => services.AddCqrs(typeof(AddCqrsTests).Assembly));

        Assert.Equal(
            $"'{nameof(SampleCommand)}' already has a handler, '{otherHandler.Name}'; found another, "
            + $"'{nameof(SampleCommandHandler)}'. A command or query has exactly one handler.",
            exception.Message);
    }

    [Fact]
    public void AddCqrs_WhenCommandAlreadyHasAFactoryRegistration_ShouldThrowInvalidOperationException()
    {
        var services = new ServiceCollection();
        services.AddScoped<ICommandHandler<SampleCommand>>(_ => new SampleCommandHandler());

        var exception = Assert.Throws<InvalidOperationException>(() => services.AddCqrs(typeof(AddCqrsTests).Assembly));

        Assert.Contains("'a factory or instance registration'", exception.Message);
    }

    // A second handler outside the test assembly: one inside it would make every scan of the assembly throw.
    private static Type EmitHandler(Type handlerInterface)
    {
        var module = AssemblyBuilder
            .DefineDynamicAssembly(new AssemblyName("DynamicHandlers"), AssemblyBuilderAccess.Run)
            .DefineDynamicModule("DynamicHandlers");
        var type = module.DefineType("OtherHandler", TypeAttributes.Public | TypeAttributes.Sealed | TypeAttributes.Class);
        type.AddInterfaceImplementation(handlerInterface);

        var method = handlerInterface.GetMethod("HandleAsync")!;
        var implementation = type.DefineMethod(
            method.Name,
            MethodAttributes.Public | MethodAttributes.Virtual | MethodAttributes.Final | MethodAttributes.HideBySig | MethodAttributes.NewSlot,
            method.ReturnType,
            method.GetParameters().Select(p => p.ParameterType).ToArray());
        var il = implementation.GetILGenerator();
        il.Emit(OpCodes.Ldnull);
        il.Emit(OpCodes.Ret);
        type.DefineMethodOverride(implementation, method);

        return type.CreateType();
    }
}