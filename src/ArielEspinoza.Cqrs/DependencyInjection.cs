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
    /// <remarks>
    /// A command or query has exactly one handler. Scanning the same handler again, also after
    /// <c>UseCqrsBehaviors</c>, registers nothing new; a second class for the same command or query throws instead of
    /// silently replacing the first one.
    /// </remarks>
    /// <param name="services">The service collection.</param>
    /// <param name="assemblies">Assemblies to scan; duplicates are ignored.</param>
    /// <returns>The same <paramref name="services"/>, for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="services"/> or <paramref name="assemblies"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="assemblies"/> is empty.</exception>
    /// <exception cref="InvalidOperationException">
    /// A command or query already has a handler of another type, found in the scan or registered before it.
    /// </exception>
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
                AddHandler(services, serviceType, implementationType);
            }
        }

        return services;
    }

    // A second handler type would silently replace the first one, since the container resolves the last registration.
    private static void AddHandler(IServiceCollection services, Type serviceType, Type implementationType)
    {
        // Handlers decorated by UseCqrsBehaviors keep their original registration as a keyed service.
        var registered = services
            .Where(d => d.ServiceType == serviceType)
            .Select(d => d.IsKeyedService ? d.KeyedImplementationType : d.ImplementationType)
            .ToList();

        if (registered.Count == 0)
        {
            services.AddScoped(serviceType, implementationType);
            return;
        }

        if (registered.Contains(implementationType))
            return;

        var current = registered.FirstOrDefault(t => t is not null)?.Name ?? "a factory or instance registration";
        throw new InvalidOperationException(
            $"'{serviceType.GetGenericArguments()[0].Name}' already has a handler, '{current}'; found another, "
            + $"'{implementationType.Name}'. A command or query has exactly one handler.");
    }
}