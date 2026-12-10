namespace ArielEspinoza.Cqrs;

/// <summary>
/// A request that reads data without changing state; handled by an <see cref="IQueryHandler{TQuery, TResponse}"/>.
/// </summary>
/// <typeparam name="TResponse">Type of the data returned on success.</typeparam>
public interface IQuery<TResponse>;