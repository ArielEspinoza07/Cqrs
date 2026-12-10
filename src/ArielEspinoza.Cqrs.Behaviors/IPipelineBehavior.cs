using ArielEspinoza.Results;

namespace ArielEspinoza.Cqrs.Behaviors;

/// <summary>Invokes the next behavior in the pipeline, or the handler when it is the last one.</summary>
public delegate Task<Result> PipelineNextHandler();

/// <summary>Invokes the next behavior in the pipeline, or the handler when it is the last one.</summary>
/// <typeparam name="TResponse">Type of the value returned on success.</typeparam>
public delegate Task<Result<TResponse>> PipelineNextHandler<TResponse>();

/// <summary>
/// Wraps the handling of commands that return no value (<see cref="ICommand"/>), for cross-cutting concerns such as
/// logging, validation or transactions. Register it with <see cref="DependencyInjection.AddCqrsBehavior"/>.
/// </summary>
/// <typeparam name="TRequest">The command type.</typeparam>
public interface IPipelineBehavior<in TRequest>
{
    /// <summary>Runs the behavior.</summary>
    /// <param name="request">The command being handled.</param>
    /// <param name="nextHandler">
    /// Continues the pipeline. Not calling it short-circuits the handler, e.g. to return a validation failure.
    /// </param>
    /// <param name="ct">Cancels the operation.</param>
    /// <returns>The result of the pipeline, possibly replaced by the behavior.</returns>
    Task<Result> HandleAsync(TRequest request, PipelineNextHandler nextHandler, CancellationToken ct);
}

/// <summary>
/// Wraps the handling of queries and of commands that return a value (<see cref="IQuery{TResponse}"/>,
/// <see cref="ICommand{TResponse}"/>). Register it with <see cref="DependencyInjection.AddCqrsBehavior"/>.
/// </summary>
/// <typeparam name="TRequest">The query or command type.</typeparam>
/// <typeparam name="TResponse">Type of the value returned on success.</typeparam>
public interface IPipelineBehavior<in TRequest, TResponse>
{
    /// <summary>Runs the behavior.</summary>
    /// <param name="request">The query or command being handled.</param>
    /// <param name="nextHandler">
    /// Continues the pipeline. Not calling it short-circuits the handler, e.g. to return a cached response.
    /// </param>
    /// <param name="ct">Cancels the operation.</param>
    /// <returns>The result of the pipeline, possibly replaced by the behavior.</returns>
    Task<Result<TResponse>> HandleAsync(TRequest request, PipelineNextHandler<TResponse> nextHandler, CancellationToken ct);
}