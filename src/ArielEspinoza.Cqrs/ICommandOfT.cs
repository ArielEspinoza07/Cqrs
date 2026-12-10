namespace ArielEspinoza.Cqrs;

/// <summary>
/// A request that changes state and returns a <typeparamref name="TResponse"/>, such as the id of a created entity;
/// handled by an <see cref="ICommandHandler{TCommand, TResponse}"/>.
/// </summary>
/// <typeparam name="TResponse">Type of the value returned on success.</typeparam>
public interface ICommand<TResponse>;