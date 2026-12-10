namespace ArielEspinoza.Cqrs.Streaming;

/// <summary>
/// A query that streams its results as an <see cref="IAsyncEnumerable{T}"/>, for large or incremental datasets;
/// handled by an <see cref="IStreamQueryHandler{TQuery, TResponse}"/>.
/// </summary>
/// <typeparam name="TResponse">Type of each streamed item.</typeparam>
public interface IStreamQuery<out TResponse>;