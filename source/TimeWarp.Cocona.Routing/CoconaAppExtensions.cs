using Microsoft.Extensions.DependencyInjection;
using TimeWarp.Cocona.Routing.Endpoints;

namespace TimeWarp.Cocona.Routing;

/// <summary>
/// Extension methods for adding routes to CoconaApp.
/// </summary>
public static class CoconaAppExtensions
{
    /// <summary>
    /// Adds a route with the specified pattern and handler.
    /// </summary>
    /// <param name="app">The Cocona app instance.</param>
    /// <param name="routePattern">The route pattern (e.g., "git commit --amend").</param>
    /// <param name="handler">The delegate to invoke when the route is matched.</param>
    /// <returns>The app instance for chaining.</returns>
    public static T AddRoute<T>(this T app, string routePattern, Delegate handler) where T : class
    {
        // Get the service provider from the app
        var serviceProviderProperty = app.GetType().GetProperty("Services");
        if (serviceProviderProperty == null)
        {
            throw new InvalidOperationException("Cannot find Services property on the app instance.");
        }
        
        var serviceProvider = serviceProviderProperty.GetValue(app) as IServiceProvider;
        if (serviceProvider == null)
        {
            throw new InvalidOperationException("Cannot get service provider from app instance.");
        }
        
        var endpointBuilder = serviceProvider.GetService<IEndpointCollectionBuilder>();
        if (endpointBuilder == null)
        {
            throw new InvalidOperationException(
                "IEndpointCollectionBuilder not found. Make sure to call AddCoconaRouting() during app configuration.");
        }
        
        endpointBuilder.AddRoute(routePattern, handler);
        return app;
    }
    
    /// <summary>
    /// Adds a route with the specified pattern, handler, and description.
    /// </summary>
    /// <param name="app">The Cocona app instance.</param>
    /// <param name="routePattern">The route pattern (e.g., "git commit --amend").</param>
    /// <param name="handler">The delegate to invoke when the route is matched.</param>
    /// <param name="description">A description of what this route does.</param>
    /// <returns>The app instance for chaining.</returns>
    public static T AddRoute<T>(this T app, string routePattern, Delegate handler, string description) where T : class
    {
        // Get the service provider from the app
        var serviceProviderProperty = app.GetType().GetProperty("Services");
        if (serviceProviderProperty == null)
        {
            throw new InvalidOperationException("Cannot find Services property on the app instance.");
        }
        
        var serviceProvider = serviceProviderProperty.GetValue(app) as IServiceProvider;
        if (serviceProvider == null)
        {
            throw new InvalidOperationException("Cannot get service provider from app instance.");
        }
        
        var endpointBuilder = serviceProvider.GetService<IEndpointCollectionBuilder>();
        if (endpointBuilder == null)
        {
            throw new InvalidOperationException(
                "IEndpointCollectionBuilder not found. Make sure to call AddCoconaRouting() during app configuration.");
        }
        
        endpointBuilder.AddRoute(routePattern, handler, description);
        return app;
    }
}