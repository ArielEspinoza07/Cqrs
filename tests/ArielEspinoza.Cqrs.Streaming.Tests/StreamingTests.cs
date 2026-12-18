using System.Runtime.CompilerServices;

using Microsoft.Extensions.DependencyInjection;

namespace ArielEspinoza.Cqrs.Streaming.Tests;

public sealed class StreamingTests
{
    public sealed record SequenceStreamQuery(int Count) : IStreamQuery<int>;

    public sealed class SequenceStreamQueryHandler : IStreamQueryHandler<SequenceStreamQuery, int>
    {
        public async IAsyncEnumerable<int> HandleAsync(
            SequenceStreamQuery query,
            [EnumeratorCancellation] CancellationToken ct)
        {
            for (var i = 1; i <= query.Count; i++)
            {
                ct.ThrowIfCancellationRequested();
                await Task.Yield();
                yield return i;
            }
        }
    }

    [Fact]
    public void AddCqrsStreaming_WhenAssembliesIsEmpty_ShouldThrowArgumentException()
    {
        var services = new ServiceCollection();

        Assert.Throws<ArgumentException>(() => services.AddCqrsStreaming());
    }

    [Fact]
    public void AddCqrsStreaming_WhenScannedTwice_ShouldRegisterEachHandlerOnce()
    {
        var services = new ServiceCollection();

        services.AddCqrsStreaming(typeof(StreamingTests).Assembly);
        services.AddCqrsStreaming(typeof(StreamingTests).Assembly);

        Assert.Single(services, d => d.ServiceType == typeof(IStreamQueryHandler<SequenceStreamQuery, int>));
    }

    [Fact]
    public void AddCqrsStreaming_WhenQueryAlreadyHasAnotherHandler_ShouldThrowInvalidOperationException()
    {
        var services = new ServiceCollection();
        services.AddScoped<IStreamQueryHandler<SequenceStreamQuery, int>>(_ => new SequenceStreamQueryHandler());

        var exception = Assert.Throws<InvalidOperationException>(
            () => services.AddCqrsStreaming(typeof(StreamingTests).Assembly));

        Assert.Equal(
            $"'{nameof(SequenceStreamQuery)}' already has a handler, 'a factory or instance registration'; found another, "
            + $"'{nameof(SequenceStreamQueryHandler)}'. A stream query has exactly one handler.",
            exception.Message);
    }

    [Fact]
    public async Task AddCqrsStreaming_ShouldRegisterAndStreamAllItems()
    {
        var services = new ServiceCollection();
        services.AddCqrsStreaming(typeof(StreamingTests).Assembly);

        await using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        var handler = scope.ServiceProvider.GetRequiredService<IStreamQueryHandler<SequenceStreamQuery, int>>();
        var items = new List<int>();

        await foreach (var item in handler.HandleAsync(new SequenceStreamQuery(4), CancellationToken.None))
        {
            items.Add(item);
        }

        Assert.Equal([1, 2, 3, 4], items);
    }

    [Fact]
    public async Task StreamHandler_WhenCancelled_ShouldThrowOperationCanceledException()
    {
        var services = new ServiceCollection();
        services.AddCqrsStreaming(typeof(StreamingTests).Assembly);

        await using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        var handler = scope.ServiceProvider.GetRequiredService<IStreamQueryHandler<SequenceStreamQuery, int>>();
        using var cts = new CancellationTokenSource();
        var items = new List<int>();

        await Assert.ThrowsAsync<OperationCanceledException>(async () =>
        {
            await foreach (var item in handler.HandleAsync(new SequenceStreamQuery(10), cts.Token))
            {
                items.Add(item);
                if (items.Count == 2)
                {
                    await cts.CancelAsync();
                }
            }
        });

        Assert.Equal([1, 2], items);
    }
}