using Microsoft.Extensions.DependencyInjection;

namespace ArielEspinoza.Cqrs.Behaviors;

public static class DependencyInjection
{
    private static readonly Type[] BehaviorInterfaces = [typeof(IPipelineBehavior<>), typeof(IPipelineBehavior<,>)];

    private static readonly (Type Handler, Type Decorator)[] Decorators =
    [
        (typeof(ICommandHandler<>), typeof(CommandHandlerDecorator<>)),
        (typeof(ICommandHandler<,>), typeof(CommandWithResponseHandlerDecorator<,>)),
        (typeof(IQueryHandler<,>), typeof(QueryHandlerDecorator<,>)),
    ];

    // Original handler registrations are kept under this key, so the container still creates and disposes them.
    private static readonly object DecoratedHandlerKey = new();

    public static IServiceCollection AddCqrsBehavior(
        this IServiceCollection services,
        Type behaviorType)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(behaviorType);

        if (behaviorType.IsAbstract)
            throw new ArgumentException($"Behavior type '{DisplayName(behaviorType)}' must be a concrete class.", nameof(behaviorType));

        var behaviorInterfaces = behaviorType.GetInterfaces()
            .Where(i => i.IsGenericType && BehaviorInterfaces.Contains(i.GetGenericTypeDefinition()))
            .ToList();

        if (behaviorInterfaces.Count == 0)
            throw new ArgumentException(
                $"Type '{DisplayName(behaviorType)}' does not implement IPipelineBehavior<> or IPipelineBehavior<,>.",
                nameof(behaviorType));

        if (!behaviorType.IsGenericTypeDefinition)
        {
            foreach (var serviceType in behaviorInterfaces)
                services.AddScoped(serviceType, behaviorType);

            return services;
        }

        // The container closes open generics by position, so the behavior must declare exactly the interface's parameters.
        var genericParameters = behaviorType.GetGenericArguments();
        var mappableInterfaces = behaviorInterfaces
            .Where(i => i.GetGenericArguments().SequenceEqual(genericParameters))
            .ToList();

        if (mappableInterfaces.Count == 0)
            throw new ArgumentException(
                $"Open generic behavior '{DisplayName(behaviorType)}' must declare the same generic parameters as the behavior "
                + "interface, e.g. Behavior<TRequest> : IPipelineBehavior<TRequest> or Behavior<TRequest, TResponse> : "
                + "IPipelineBehavior<TRequest, TResponse>. Register a closed type for behaviors that only apply to specific "
                + "requests or responses.",
                nameof(behaviorType));

        foreach (var serviceType in mappableInterfaces)
            services.AddScoped(serviceType.GetGenericTypeDefinition(), behaviorType);

        return services;
    }

    public static IServiceCollection UseCqrsBehaviors(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        var handlers = services.Where(d => !d.IsKeyedService && DecoratorFor(d.ServiceType) is not null).ToList();

        if (handlers.Count == 0)
            throw new InvalidOperationException(
                "No CQRS handlers are registered. Call AddCqrs (or register handlers) before UseCqrsBehaviors: "
                + "behaviors only wrap handlers registered before the call.");

        // Already decorated registrations are skipped, so calling it again only wraps handlers added since.
        foreach (var descriptor in handlers.Where(d => d.ImplementationFactory?.Target is not Decoration))
        {
            var serviceType = descriptor.ServiceType;
            var decoratorType = DecoratorFor(serviceType)!.MakeGenericType(serviceType.GetGenericArguments());

            services.Remove(descriptor);
            services.Add(AsDecoratedHandler(descriptor));
            services.Add(new ServiceDescriptor(
                serviceType,
                new Decoration(serviceType, decoratorType).Create,
                descriptor.Lifetime));
        }

        return services;
    }

    // "StringOnly" instead of the CLR name "StringOnly`1".
    private static string DisplayName(Type type) => type.Name.Split('`')[0];

    private static Type? DecoratorFor(Type serviceType) =>
        serviceType.IsGenericType
            ? Decorators.FirstOrDefault(d => d.Handler == serviceType.GetGenericTypeDefinition()).Decorator
            : null;

    private static ServiceDescriptor AsDecoratedHandler(ServiceDescriptor descriptor)
    {
        if (descriptor.ImplementationInstance is { } instance)
            return new ServiceDescriptor(descriptor.ServiceType, DecoratedHandlerKey, instance);

        if (descriptor.ImplementationFactory is { } factory)
            return new ServiceDescriptor(
                descriptor.ServiceType, DecoratedHandlerKey, (sp, _) => factory(sp), descriptor.Lifetime);

        return new ServiceDescriptor(
            descriptor.ServiceType, DecoratedHandlerKey, descriptor.ImplementationType!, descriptor.Lifetime);
    }

    // Creates the decorator around the original handler; also marks registrations that are already decorated.
    private sealed class Decoration(Type serviceType, Type decoratorType)
    {
        public object Create(IServiceProvider services) =>
            ActivatorUtilities.CreateInstance(
                services,
                decoratorType,
                services.GetRequiredKeyedService(serviceType, DecoratedHandlerKey));
    }
}