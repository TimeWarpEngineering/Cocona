// using Cocona.Routing;
// using Microsoft.Extensions.DependencyInjection;

// namespace Cocona;

// /// <summary>
// /// Extension methods for adding route-based endpoints to a Cocona application.
// /// </summary>
// public static class CoconaAppRouteExtensions
// {
//     /// <summary>
//     /// Adds a route-based endpoint to the application.
//     /// </summary>
//     /// <param name="app">The Cocona application.</param>
//     /// <param name="routePattern">The route pattern (e.g., "git commit --amend").</param>
//     /// <param name="handler">The handler to invoke when the route is matched.</param>
//     /// <returns>The Cocona application for method chaining.</returns>
//     public static CoconaApp AddRoute(this CoconaApp app, string routePattern, Delegate handler)
//     {
//         var endpointBuilder = app.Services.GetRequiredService<IEndpointCollectionBuilder>();
//         endpointBuilder.AddRoute(routePattern, handler);
//         return app;
//     }
    
//     /// <summary>
//     /// Adds a route-based endpoint to the application with a description.
//     /// </summary>
//     /// <param name="app">The Cocona application.</param>
//     /// <param name="routePattern">The route pattern (e.g., "git commit --amend").</param>
//     /// <param name="handler">The handler to invoke when the route is matched.</param>
//     /// <param name="description">A description of what this route does.</param>
//     /// <returns>The Cocona application for method chaining.</returns>
//     public static CoconaApp AddRoute(this CoconaApp app, string routePattern, Delegate handler, string description)
//     {
//         var endpointBuilder = app.Services.GetRequiredService<IEndpointCollectionBuilder>();
//         endpointBuilder.AddRoute(routePattern, handler, new RouteDescriptionAttribute(description));
//         return app;
//     }
// }

/// <summary>
/// Attribute to provide a description for a route endpoint.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public class RouteDescriptionAttribute : Attribute
{
    public string Description { get; }
    
    public RouteDescriptionAttribute(string description)
    {
        Description = description;
    }
}