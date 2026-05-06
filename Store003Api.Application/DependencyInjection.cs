using Microsoft.Extensions.DependencyInjection;
using FluentValidation;
using System.Reflection;
using Store003Api.Application.Behaviors;
using Store003Api.Application.Mediator;

namespace Store003Api.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var assembly = typeof(DependencyInjection).Assembly;

        services.AddValidatorsFromAssembly(assembly);

        // Register all IRequestHandler<,> implementations via assembly scanning
        foreach (var type in assembly.GetTypes().Where(t => t.IsClass && !t.IsAbstract))
        {
            foreach (var iface in type.GetInterfaces()
                .Where(i => i.IsGenericType &&
                            i.GetGenericTypeDefinition() == typeof(IRequestHandler<,>)))
            {
                services.AddTransient(iface, type);
            }
        }

        // Pipeline behaviors — registered in execution order (first = outermost)
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));

        // Register the custom mediator
        services.AddTransient<IMediator, Mediator.Mediator>();

        return services;
    }
}
