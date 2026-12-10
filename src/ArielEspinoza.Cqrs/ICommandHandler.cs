using ArielEspinoza.Results;

namespace ArielEspinoza.Cqrs;

/// <summary>Handles a <typeparamref name="TCommand"/>. Registered automatically by <see cref="DependencyInjection.AddCqrs"/>.</summary>
/// <typeparam name="TCommand">The command handled.</typeparam>
public interface ICommandHandler<in TCommand>
    where TCommand : ICommand
{
    /// <summary>Executes the command.</summary>
    /// <param name="command">The command to execute.</param>
    /// <param name="ct">Cancels the operation.</param>
    /// <returns>A success, or a failure describing why the command could not be executed.</returns>
    Task<Result> HandleAsync(TCommand command, CancellationToken ct);
}