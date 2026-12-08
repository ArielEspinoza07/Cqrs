using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ArielEspinoza.Cqrs.Behaviors;


public static class DependencyInjection
{
    public static IServiceCollection AddCqrsBehavior(
        this IServiceCollection services,
        Type behaviorType)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(behaviorType);

        if (behaviorType.IsGenericTypeDefinition)
        {
            var genericParamCount = behaviorType.GetGenericArguments().Length;

            if (genericParamCount == 1)
            {
                services.AddScoped(typeof(IPipelineBehavior<>), behaviorType);
                return services;
            }

            if (genericParamCount == 2)
            {
                services.AddScoped(typeof(IPipelineBehavior<,>), behaviorType);
                return services;
            }

            throw new ArgumentException(
                "Open generic behavior types must have 1 or 2 generic type parameters.",
                nameof(behaviorType));
        }

        var implementedInterfaces = behaviorType.GetInterfaces()
            .Where(i => i.IsGenericType &&
                (i.GetGenericTypeDefinition() == typeof(IPipelineBehavior<>) ||
                 i.GetGenericTypeDefinition() == typeof(IPipelineBehavior<,>)))
            .ToList();

        if (implementedInterfaces.Count == 0)
        {
            throw new ArgumentException(
                $"Type '{behaviorType.Name}' does not implement IPipelineBehavior<> or IPipelineBehavior<,>.",
                nameof(behaviorType));
        }

        foreach (var serviceType in implementedInterfaces)
        {
            services.AddScoped(serviceType, behaviorType);
        }

        return services;
    }

    public static IServiceCollection UseCqrsBehaviors(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        DecorateHandlers(services, typeof(ICommandHandler<>), typeof(CommandHandlerDecorator<>));
        DecorateHandlers(services, typeof(ICommandHandler<,>), typeof(CommandWithResponseHandlerDecorator<,>));
        DecorateHandlers(services, typeof(IQueryHandler<,>), typeof(QueryHandlerDecorator<,>));

        return services;
    }

    private static void DecorateHandlers(
        IServiceCollection services,
        Type openHandlerInterface,
        Type openDecoratorType)
    {
        var descriptorsToDecorate = services
            .Where(d => d.ServiceType.IsGenericType &&
                        d.ServiceType.GetGenericTypeDefinition() == openHandlerInterface)
            .ToList();

        foreach (var descriptor in descriptorsToDecorate)
        {
            var genericArgs = descriptor.ServiceType.GetGenericArguments();
            var closedDecoratorType = openDecoratorType.MakeGenericType(genericArgs);

            var decoratedDescriptor = ServiceDescriptor.Describe(
                descriptor.ServiceType,
                sp =>
                {
                    var innerHandler = ResolveInnerHandler(sp, descriptor);
                    return ActivatorUtilities.CreateInstance(sp, closedDecoratorType, innerHandler);
                },
                descriptor.Lifetime);

            services.Replace(decoratedDescriptor);
        }
    }

    private static object ResolveInnerHandler(IServiceProvider sp, ServiceDescriptor descriptor)
    {
        if (descriptor.ImplementationInstance is not null)
        {
            return descriptor.ImplementationInstance;
        }

        if (descriptor.ImplementationFactory is not null)
        {
            return descriptor.ImplementationFactory(sp);
        }

        return ActivatorUtilities.GetServiceOrCreateInstance(sp, descriptor.ImplementationType!);
    }
}