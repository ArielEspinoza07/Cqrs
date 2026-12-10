using System.Reflection;

using Microsoft.Extensions.DependencyInjection;

namespace ArielEspinoza.Cqrs;

/// <summary>Registers CQRS handlers in an <see cref="IServiceCollection"/>.</summary>
public static class DependencyInjection
{
    private static readonly Type[] HandlerInterfaces =
    [
        typeof(ICommandHandler<>),
        typeof(ICommandHandler<,>),
        typeof(IQueryHandler<,>)
    ];

    /// <summary>
    /// Scans <paramref name="assemblies"/> for concrete, non-generic classes implementing
    /// <see cref="ICommandHandler{TCommand}"/>, <see cref="ICommandHandler{TCommand, TResponse}"/> or
    /// <see cref="IQueryHandler{TQuery, TResponse}"/>, and registers each with a scoped lifetime under the handler
    /// interfaces it implements. The concrete types themselves are not registered.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="assemblies">Assemblies to scan; duplicates are ignored.</param>
    /// <returns>The same <paramref name="services"/>, for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="services"/> or <paramref name="assemblies"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="assemblies"/> is empty.</exception>
    public static IServiceCollection AddCqrs(
        this IServiceCollection services,
        params Assembly[] assemblies)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(assemblies);

        if (assemblies.Length == 0)
            throw new ArgumentException("At least one assembly must be provided to scan for handlers.", nameof(assemblies));

        var handlerTypes = assemblies
            .Distinct()
            .SelectMany(a => a.GetTypes())
            .Where(t => t is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false });

        foreach (var implementationType in handlerTypes)
        {
            var matchingInterfaces = implementationType.GetInterfaces()
                .Where(i => i.IsGenericType && HandlerInterfaces.Contains(i.GetGenericTypeDefinition()));

            foreach (var serviceType in matchingInterfaces)
            {
                services.AddScoped(serviceType, implementationType);
            }
        }

        return services;
    }
}