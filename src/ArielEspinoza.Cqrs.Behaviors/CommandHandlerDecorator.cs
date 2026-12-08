using ArielEspinoza.Results;

namespace ArielEspinoza.Cqrs.Behaviors;

internal sealed class CommandHandlerDecorator<TCommand>(
    ICommandHandler<TCommand> innerHandler,
    IEnumerable<IPipelineBehavior<TCommand>> behaviors)
    : ICommandHandler<TCommand>
    where TCommand : ICommand
{
    public Task<Result> HandleAsync(TCommand command, CancellationToken ct)
    {
        PipelineNextHandler pipeline = () => innerHandler.HandleAsync(command, ct);

        foreach (var behavior in behaviors.Reverse())
        {
            var next = pipeline;
            pipeline = () => behavior.HandleAsync(command, next, ct);
        }

        return pipeline();
    }
}