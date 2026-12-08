using System.Reflection;

using Microsoft.Extensions.DependencyInjection;

namespace ArielEspinoza.Cqrs.Streaming;

public static class DependencyInjection
{
    private static readonly Type StreamHandlerInterface = typeof(IStreamQueryHandler<,>);

    public static IServiceCollection AddCqrsStreaming(
        this IServiceCollection services,
        params Assembly[] assemblies)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(assemblies);

        if (assemblies.Length == 0)
        {
            throw new ArgumentException("At least one assembly must be provided to scan for handlers.", nameof(assemblies));
        }

        var handlerTypes = assemblies
            .Distinct()
            .SelectMany(a => a.GetTypes())
            .Where(t => t is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false });

        foreach (var implementationType in handlerTypes)
        {
            var matchingInterfaces = implementationType.GetInterfaces()
                .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == StreamHandlerInterface)
                .ToList();

            if (matchingInterfaces.Count > 0)
            {
                services.AddScoped(implementationType);

                foreach (var serviceType in matchingInterfaces)
                {
                    services.AddScoped(serviceType, sp => sp.GetRequiredService(implementationType));
                }
            }
        }

        return services;
    }
}