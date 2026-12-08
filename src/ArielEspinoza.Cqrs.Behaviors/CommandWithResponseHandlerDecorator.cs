using ArielEspinoza.Results;

namespace ArielEspinoza.Cqrs.Behaviors;

internal sealed class CommandWithResponseHandlerDecorator<TCommand, TResponse>(
    ICommandHandler<TCommand, TResponse> innerHandler,
    IEnumerable<IPipelineBehavior<TCommand, TResponse>> behaviors)
    : ICommandHandler<TCommand, TResponse>
    where TCommand : ICommand<TResponse>
{
    public Task<Result<TResponse>> HandleAsync(TCommand command, CancellationToken ct)
    {
        PipelineNextHandler<TResponse> pipeline = () => innerHandler.HandleAsync(command, ct);

        foreach (var behavior in behaviors.Reverse())
        {
            var next = pipeline;
            pipeline = () => behavior.HandleAsync(command, next, ct);
        }

        return pipeline();
    }
}