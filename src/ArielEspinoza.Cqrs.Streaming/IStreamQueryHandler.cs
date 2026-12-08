namespace ArielEspinoza.Cqrs.Streaming;

public interface IStreamQueryHandler<in TQuery, out TResponse>
    where TQuery : IStreamQuery<TResponse>
{
    IAsyncEnumerable<TResponse> HandleAsync(TQuery query, CancellationToken ct);
}