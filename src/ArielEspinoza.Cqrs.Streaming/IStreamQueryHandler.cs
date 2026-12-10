namespace ArielEspinoza.Cqrs.Streaming;

/// <summary>
/// Handles a <typeparamref name="TQuery"/> by streaming its items. Registered automatically by
/// <see cref="DependencyInjection.AddCqrsStreaming"/>.
/// </summary>
/// <typeparam name="TQuery">The stream query handled.</typeparam>
/// <typeparam name="TResponse">Type of each streamed item.</typeparam>
public interface IStreamQueryHandler<in TQuery, out TResponse>
    where TQuery : IStreamQuery<TResponse>
{
    /// <summary>Streams the items of the query.</summary>
    /// <param name="query">The query to run.</param>
    /// <param name="ct">
    /// Cancels the stream. Implementations written as async iterators should mark it with
    /// <see cref="System.Runtime.CompilerServices.EnumeratorCancellationAttribute"/>.
    /// </param>
    /// <returns>The items, produced as they are read.</returns>
    IAsyncEnumerable<TResponse> HandleAsync(TQuery query, CancellationToken ct);
}