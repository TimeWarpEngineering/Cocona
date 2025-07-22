using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Cocona.Command;
using TimeWarp.Cocona.Routing.CommandResolver;
using TimeWarp.Cocona.Routing.Endpoints;

namespace TimeWarp.Cocona.Routing;

/// <summary>
/// Extension methods for configuring route-based command resolution in Cocona.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds route-based command resolution to the service collection.
    /// This replaces the default command resolver with a route-based resolver.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddCoconaRouting(this IServiceCollection services)
    {
        // Register the endpoint collection as a singleton
        services.TryAddSingleton<EndpointCollection>();
        services.TryAddSingleton<IEndpointCollectionBuilder, DefaultEndpointCollectionBuilder>();
        
        // Register the route-based resolver
        services.TryAddSingleton<RouteBasedCommandResolver>();
        
        // Replace the default command resolver with route-based resolver
        services.Replace(ServiceDescriptor.Singleton<ICoconaCommandResolver>(sp =>
        {
            var endpointCollection = sp.GetRequiredService<EndpointCollection>();
            return new RouteBasedCommandResolver(endpointCollection);
        }));
        
        return services;
    }
    
}