using ArielEspinoza.Results;

using Microsoft.Extensions.DependencyInjection;

namespace ArielEspinoza.Cqrs.Behaviors.Tests;

public sealed class PipelineExecutionTests
{
    public sealed record TrackedCommand(List<string> Log, bool ShouldShortCircuit = false) : ICommand;

    public sealed class TrackedCommandHandler : ICommandHandler<TrackedCommand>
    {
        public Task<Result> HandleAsync(TrackedCommand command, CancellationToken ct)
        {
            command.Log.Add("CommandHandler");
            return Task.FromResult(Result.Success());
        }
    }

    public sealed class FirstCommandBehavior<TRequest> : IPipelineBehavior<TRequest>
    {
        public async Task<Result> HandleAsync(
            TRequest request,
            PipelineNextHandler nextHandler,
            CancellationToken ct)
        {
            if (request is TrackedCommand cmd)
            {
                cmd.Log.Add("First:Before");
                if (cmd.ShouldShortCircuit)
                {
                    return Error.Failure("Pipeline.Stopped", "Short-circuited by behavior");
                }
            }

            var result = await nextHandler();

            if (request is TrackedCommand cmdAfter)
            {
                cmdAfter.Log.Add("First:After");
            }

            return result;
        }
    }

    public sealed class SecondCommandBehavior<TRequest> : IPipelineBehavior<TRequest>
    {
        public async Task<Result> HandleAsync(
            TRequest request,
            PipelineNextHandler nextHandler,
            CancellationToken ct)
        {
            if (request is TrackedCommand cmd) cmd.Log.Add("Second:Before");
            var result = await nextHandler();
            if (request is TrackedCommand cmdAfter) cmdAfter.Log.Add("Second:After");
            return result;
        }
    }

    public sealed record TrackedQuery(List<string> Log) : IQuery<string>;

    public sealed class TrackedQueryHandler : IQueryHandler<TrackedQuery, string>
    {
        public Task<Result<string>> HandleAsync(TrackedQuery query, CancellationToken ct)
        {
            query.Log.Add("QueryHandler");
            return Task.FromResult(Result.Success("Done"));
        }
    }

    public sealed class QueryOuterBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    {
        public async Task<Result<TResponse>> HandleAsync(
            TRequest request,
            PipelineNextHandler<TResponse> nextHandler,
            CancellationToken ct)
        {
            if (request is TrackedQuery q) q.Log.Add("Outer:Before");
            var result = await nextHandler();
            if (request is TrackedQuery qAfter) qAfter.Log.Add("Outer:After");
            return result;
        }
    }

    [Fact]
    public async Task UseCqrsBehaviors_ForCommand_ShouldExecuteInRegistrationOrder()
    {
        var services = new ServiceCollection();
        services.AddCqrs(typeof(PipelineExecutionTests).Assembly);
        services.AddCqrsBehavior(typeof(FirstCommandBehavior<>));
        services.AddCqrsBehavior(typeof(SecondCommandBehavior<>));
        services.UseCqrsBehaviors();

        await using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        var handler = scope.ServiceProvider.GetRequiredService<ICommandHandler<TrackedCommand>>();
        var log = new List<string>();

        var result = await handler.HandleAsync(new TrackedCommand(log), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(
            ["First:Before", "Second:Before", "CommandHandler", "Second:After", "First:After"],
            log);
    }

    [Fact]
    public async Task UseCqrsBehaviors_WhenBehaviorShortCircuits_ShouldNotInvokeHandler()
    {
        var services = new ServiceCollection();
        services.AddCqrs(typeof(PipelineExecutionTests).Assembly);
        services.AddCqrsBehavior(typeof(FirstCommandBehavior<>));
        services.AddCqrsBehavior(typeof(SecondCommandBehavior<>));
        services.UseCqrsBehaviors();

        await using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        var handler = scope.ServiceProvider.GetRequiredService<ICommandHandler<TrackedCommand>>();
        var log = new List<string>();

        var result = await handler.HandleAsync(new TrackedCommand(log, ShouldShortCircuit: true), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(["First:Before"], log);
    }

    [Fact]
    public async Task UseCqrsBehaviors_ForQuery_ShouldWrapHandlerExecution()
    {
        var services = new ServiceCollection();
        services.AddCqrs(typeof(PipelineExecutionTests).Assembly);
        services.AddCqrsBehavior(typeof(QueryOuterBehavior<,>));
        services.UseCqrsBehaviors();

        await using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        var handler = scope.ServiceProvider.GetRequiredService<IQueryHandler<TrackedQuery, string>>();
        var log = new List<string>();

        var result = await handler.HandleAsync(new TrackedQuery(log), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("Done", result.Value);
        Assert.Equal(["Outer:Before", "QueryHandler", "Outer:After"], log);
    }

    [Fact]
    public async Task AddCqrs_WhenScannedAgainAfterUseCqrsBehaviors_ShouldKeepTheDecoratedHandler()
    {
        var services = new ServiceCollection();
        services.AddCqrs(typeof(PipelineExecutionTests).Assembly);
        services.AddCqrsBehavior(typeof(FirstCommandBehavior<>));
        services.UseCqrsBehaviors();

        services.AddCqrs(typeof(PipelineExecutionTests).Assembly);

        await using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        var handler = scope.ServiceProvider.GetRequiredService<ICommandHandler<TrackedCommand>>();
        var log = new List<string>();

        var result = await handler.HandleAsync(new TrackedCommand(log), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(["First:Before", "CommandHandler", "First:After"], log);
    }
}