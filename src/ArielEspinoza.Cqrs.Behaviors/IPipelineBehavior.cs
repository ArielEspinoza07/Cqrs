using ArielEspinoza.Results;

namespace ArielEspinoza.Cqrs.Behaviors;

public delegate Task<Result> PipelineNextHandler();

public delegate Task<Result<TResponse>> PipelineNextHandler<TResponse>();

public interface IPipelineBehavior<in TRequest>
{
    Task<Result> HandleAsync(TRequest request, PipelineNextHandler nextHandler, CancellationToken ct);
}

public interface IPipelineBehavior<in TRequest, TResponse>
{
    Task<Result<TResponse>> HandleAsync(TRequest request, PipelineNextHandler<TResponse> nextHandler, CancellationToken ct);
}