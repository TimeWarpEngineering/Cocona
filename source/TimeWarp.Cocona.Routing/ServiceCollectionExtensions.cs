namespace TimeWarp.Cocona.Routing;

/// <summary>
/// Extension methods for configuring route-based command resolution in Cocona.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds route-based command resolution to the service collection.
    /// This creates a composite resolver that tries route-based resolution first,
    /// then falls back to traditional Cocona command resolution.
    /// This provides a migration path allowing both routing and traditional commands.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddCoconaRouting(this IServiceCollection services)
    {
        // Register the endpoint collection as a singleton
        services.TryAddSingleton<EndpointCollection>();
        services.TryAddSingleton<IEndpointCollectionBuilder, DefaultEndpointCollectionBuilder>();
        
        // Register type conversion
        services.TryAddSingleton<ITypeConverterRegistry, TypeConverterRegistry>();
        
        // Register command executor for Mediator integration
        services.TryAddSingleton<CommandExecutor>();
        
        // Register the route-based resolver
        services.TryAddSingleton<RouteBasedCommandResolver>();
        
        // Replace the default command resolver with a composite resolver
        services.Replace(ServiceDescriptor.Singleton<ICoconaCommandResolver>(sp =>
        {
            var endpointCollection = sp.GetRequiredService<EndpointCollection>();
            var typeConverterRegistry = sp.GetRequiredService<ITypeConverterRegistry>();
            var routeBasedResolver = new RouteBasedCommandResolver(endpointCollection, typeConverterRegistry);
            
            // Create the traditional Cocona resolver for fallback
            var commandLineParser = sp.GetRequiredService<ICoconaCommandLineParser>();
            var commandMatcher = sp.GetRequiredService<ICoconaCommandMatcher>();
            var traditionalResolver = new CoconaCommandResolver(commandLineParser, commandMatcher);
            
            // Return composite resolver that tries route-based first, then traditional
            return new CompositeCommandResolver(routeBasedResolver, traditionalResolver);
        }));
        
        return services;
    }
    
    /// <summary>
    /// Adds route-based command resolution exclusively (no fallback to traditional commands).
    /// Use this when you want to use only route-based commands without traditional Cocona commands.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddCoconaRoutingExclusive(this IServiceCollection services)
    {
        // Register the endpoint collection as a singleton
        services.TryAddSingleton<EndpointCollection>();
        services.TryAddSingleton<IEndpointCollectionBuilder, DefaultEndpointCollectionBuilder>();
        
        // Register type conversion
        services.TryAddSingleton<ITypeConverterRegistry, TypeConverterRegistry>();
        
        // Register command executor for Mediator integration
        services.TryAddSingleton<CommandExecutor>();
        
        // Register the route-based resolver
        services.TryAddSingleton<RouteBasedCommandResolver>();
        
        // Replace the default command resolver with route-based resolver only
        services.Replace(ServiceDescriptor.Singleton<ICoconaCommandResolver>(sp =>
        {
            var endpointCollection = sp.GetRequiredService<EndpointCollection>();
            var typeConverterRegistry = sp.GetRequiredService<ITypeConverterRegistry>();
            return new RouteBasedCommandResolver(endpointCollection, typeConverterRegistry);
        }));
        
        return services;
    }
    
}