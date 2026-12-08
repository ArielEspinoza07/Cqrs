using ArielEspinoza.Cqrs;
using ArielEspinoza.Results;

using Microsoft.Extensions.DependencyInjection;

namespace ArielEspinoza.Cqrs.Tests.Cqrs;

public sealed class HandlerExecutionTests
{
    public sealed record CreateItemCommand(string Name) : ICommand;

    public sealed class CreateItemCommandHandler : ICommandHandler<CreateItemCommand>
    {
        public Task<Result> HandleAsync(CreateItemCommand command, CancellationToken ct)
            => Task.FromResult(Result.Success());
    }

    public sealed record MultiplyCommand(int A, int B) : ICommand<int>;

    public sealed class MultiplyCommandHandler : ICommandHandler<MultiplyCommand, int>
    {
        public Task<Result<int>> HandleAsync(MultiplyCommand command, CancellationToken ct)
            => Task.FromResult(Result.Success(command.A * command.B));
    }

    public sealed record GreetQuery(string Name) : IQuery<string>;

    public sealed class GreetQueryHandler : IQueryHandler<GreetQuery, string>
    {
        public Task<Result<string>> HandleAsync(GreetQuery query, CancellationToken ct)
            => Task.FromResult(Result.Success($"Hello, {query.Name}!"));
    }

    [Fact]
    public async Task CommandHandler_ShouldExecuteAndReturnSuccess()
    {
        var services = new ServiceCollection();
        services.AddCqrs(typeof(HandlerExecutionTests).Assembly);

        await using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        var handler = scope.ServiceProvider.GetRequiredService<ICommandHandler<CreateItemCommand>>();
        var result = await handler.HandleAsync(new CreateItemCommand("Laptop"), CancellationToken.None);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task CommandWithResponseHandler_ShouldExecuteAndReturnValue()
    {
        var services = new ServiceCollection();
        services.AddCqrs(typeof(HandlerExecutionTests).Assembly);

        await using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        var handler = scope.ServiceProvider.GetRequiredService<ICommandHandler<MultiplyCommand, int>>();
        var result = await handler.HandleAsync(new MultiplyCommand(6, 7), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(42, result.Value);
    }

    [Fact]
    public async Task QueryHandler_ShouldExecuteAndReturnValue()
    {
        var services = new ServiceCollection();
        services.AddCqrs(typeof(HandlerExecutionTests).Assembly);

        await using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        var handler = scope.ServiceProvider.GetRequiredService<IQueryHandler<GreetQuery, string>>();
        var result = await handler.HandleAsync(new GreetQuery("Ariel"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("Hello, Ariel!", result.Value);
    }
}