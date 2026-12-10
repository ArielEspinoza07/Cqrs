using ArielEspinoza.Results;

namespace ArielEspinoza.Cqrs;

/// <summary>
/// Handles a <typeparamref name="TQuery"/>. Registered automatically by <see cref="DependencyInjection.AddCqrs"/>.
/// </summary>
/// <typeparam name="TQuery">The query handled.</typeparam>
/// <typeparam name="TResponse">Type of the data returned on success.</typeparam>
public interface IQueryHandler<in TQuery, TResponse>
    where TQuery : IQuery<TResponse>
{
    /// <summary>Runs the query.</summary>
    /// <param name="query">The query to run.</param>
    /// <param name="ct">Cancels the operation.</param>
    /// <returns>A success carrying the data, or a failure such as a not found error.</returns>
    Task<Result<TResponse>> HandleAsync(TQuery query, CancellationToken ct);
}