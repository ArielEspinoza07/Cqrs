using ArielEspinoza.Results;

namespace ArielEspinoza.Cqrs.Behaviors;

internal sealed class QueryHandlerDecorator<TQuery, TResponse>(
    IQueryHandler<TQuery, TResponse> innerHandler,
    IEnumerable<IPipelineBehavior<TQuery, TResponse>> behaviors)
    : IQueryHandler<TQuery, TResponse>
    where TQuery : IQuery<TResponse>
{
    public Task<Result<TResponse>> HandleAsync(TQuery query, CancellationToken ct)
    {
        PipelineNextHandler<TResponse> pipeline = () => innerHandler.HandleAsync(query, ct);

        foreach (var behavior in behaviors.Reverse())
        {
            var next = pipeline;
            pipeline = () => behavior.HandleAsync(query, next, ct);
        }

        return pipeline();
    }
}