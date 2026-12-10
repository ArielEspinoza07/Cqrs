using ArielEspinoza.Results;

using Microsoft.Extensions.DependencyInjection;

namespace ArielEspinoza.Cqrs.Behaviors.Tests;

public sealed class UseCqrsBehaviorsTests
{
    public sealed class DisposalLog
    {
        public List<string> Entries { get; } = [];
    }

    public sealed record Ping(List<string> Log) : ICommand;

    public sealed class PingHandler(DisposalLog disposals) : ICommandHandler<Ping>, IDisposable
    {
        public Task<Result> HandleAsync(Ping command, CancellationToken ct)
        {
            command.Log.Add("handler");
            return Task.FromResult(Result.Success());
        }

        public void Dispose() => disposals.Entries.Add(nameof(PingHandler));
    }

    public sealed record Pong(List<string> Log) : ICommand;

    public sealed class PongHandler : ICommandHandler<Pong>
    {
        public Task<Result> HandleAsync(Pong command, CancellationToken ct)
        {
            command.Log.Add("handler");
            return Task.FromResult(Result.Success());
        }
    }

    public sealed record Multiply(List<string> Log, int A, int B) : ICommand<int>;

    public sealed class MultiplyHandler : ICommandHandler<Multiply, int>
    {
        public Task<Result<int>> HandleAsync(Multiply command, CancellationToken ct)
        {
            command.Log.Add("handler");
            return Task.FromResult(Result.Success(command.A * command.B));
        }
    }

    public sealed class LoggingBehavior<TRequest> : IPipelineBehavior<TRequest>
    {
        public async Task<Result> HandleAsync(TRequest request, PipelineNextHandler nextHandler, CancellationToken ct)
        {
            Logs(request)?.Add("behavior");
            return await nextHandler();
        }
    }

    public sealed class LoggingBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    {
        public async Task<Result<TResponse>> HandleAsync(
            TRequest request,
            PipelineNextHandler<TResponse> nextHandler,
            CancellationToken ct)
        {
            Logs(request)?.Add("behavior");
            return await nextHandler();
        }
    }

    private static List<string>? Logs(object? request) => request switch
    {
        Ping ping => ping.Log,
        Pong pong => pong.Log,
        Multiply multiply => multiply.Log,
        _ => null,
    };

    [Fact]
    public async Task UseCqrsBehaviors_ShouldDisposeDecoratedHandlersWithTheirScope()
    {
        var services = new ServiceCollection()
            .AddSingleton<DisposalLog>()
            .AddScoped<ICommandHandler<Ping>, PingHandler>()
            .AddCqrsBehavior(typeof(LoggingBehavior<>))
            .UseCqrsBehaviors();

        await using var provider = services.BuildServiceProvider();
        using (var scope = provider.CreateScope())
        {
            var handler = scope.ServiceProvider.GetRequiredService<ICommandHandler<Ping>>();
            await handler.HandleAsync(new Ping([]), CancellationToken.None);
        }

        Assert.Equal([nameof(PingHandler)], provider.GetRequiredService<DisposalLog>().Entries);
    }

    [Fact]
    public async Task UseCqrsBehaviors_ShouldApplyBehaviorsOnce_WhenCalledTwice()
    {
        var services = new ServiceCollection()
            .AddScoped<ICommandHandler<Pong>, PongHandler>()
            .AddCqrsBehavior(typeof(LoggingBehavior<>))
            .UseCqrsBehaviors()
            .UseCqrsBehaviors();

        var log = await HandleAsync(services, new Pong([]));

        Assert.Equal(["behavior", "handler"], log);
    }

    [Fact]
    public async Task UseCqrsBehaviors_ShouldDecorateHandlersRegisteredSinceThePreviousCall()
    {
        var services = new ServiceCollection()
            .AddScoped<ICommandHandler<Pong>, PongHandler>()
            .AddCqrsBehavior(typeof(LoggingBehavior<>))
            .UseCqrsBehaviors()
            .AddSingleton<DisposalLog>()
            .AddScoped<ICommandHandler<Ping>, PingHandler>()
            .UseCqrsBehaviors();

        Assert.Equal(["behavior", "handler"], await HandleAsync(services, new Ping([])));
        Assert.Equal(["behavior", "handler"], await HandleAsync(services, new Pong([])));
    }

    [Fact]
    public void UseCqrsBehaviors_ShouldThrow_WhenNoHandlersAreRegistered()
    {
        var services = new ServiceCollection().AddCqrsBehavior(typeof(LoggingBehavior<>));

        var ex = Assert.Throws<InvalidOperationException>(() => services.UseCqrsBehaviors());

        Assert.Contains("AddCqrs", ex.Message);
    }

    [Fact]
    public async Task UseCqrsBehaviors_ShouldWrapCommandsWithResponse()
    {
        var services = new ServiceCollection()
            .AddScoped<ICommandHandler<Multiply, int>, MultiplyHandler>()
            .AddCqrsBehavior(typeof(LoggingBehavior<,>))
            .UseCqrsBehaviors();

        await using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var handler = scope.ServiceProvider.GetRequiredService<ICommandHandler<Multiply, int>>();
        var command = new Multiply([], 6, 7);

        var result = await handler.HandleAsync(command, CancellationToken.None);

        Assert.Equal(42, result.Value);
        Assert.Equal(["behavior", "handler"], command.Log);
    }

    private static async Task<List<string>> HandleAsync<TCommand>(IServiceCollection services, TCommand command)
        where TCommand : ICommand
    {
        await using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        await scope.ServiceProvider.GetRequiredService<ICommandHandler<TCommand>>()
            .HandleAsync(command, CancellationToken.None);

        return Logs(command)!;
    }
}