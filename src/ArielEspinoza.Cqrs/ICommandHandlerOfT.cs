using ArielEspinoza.Results;

namespace ArielEspinoza.Cqrs;

/// <summary>
/// Handles a <typeparamref name="TCommand"/> that returns a <typeparamref name="TResponse"/>.
/// Registered automatically by <see cref="DependencyInjection.AddCqrs"/>.
/// </summary>
/// <typeparam name="TCommand">The command handled.</typeparam>
/// <typeparam name="TResponse">Type of the value returned on success.</typeparam>
public interface ICommandHandler<in TCommand, TResponse>
    where TCommand : ICommand<TResponse>
{
    /// <summary>Executes the command.</summary>
    /// <param name="command">The command to execute.</param>
    /// <param name="ct">Cancels the operation.</param>
    /// <returns>A success carrying the response, or a failure describing why the command could not be executed.</returns>
    Task<Result<TResponse>> HandleAsync(TCommand command, CancellationToken ct);
}