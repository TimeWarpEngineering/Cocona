using Cocona;
using TimeWarp.Mediator;

namespace TimeWarp.Cocona.Routing.Extensions;

/// <summary>
/// Extension methods for adding command-based routes using Mediator pattern.
/// </summary>
public static class CommandRouteExtensions
{
    /// <summary>
    /// Adds a route that uses a command object and Mediator pattern.
    /// </summary>
    /// <typeparam name="TCommand">The command type that implements IRequest</typeparam>
    /// <param name="app">The Cocona app</param>
    /// <param name="routePattern">The route pattern (e.g., "user create {name} {email}")</param>
    /// <param name="description">Optional description for help text</param>
    public static CoconaApp AddRoute<TCommand>(this CoconaApp app, string routePattern, string? description = null)
        where TCommand : IRequest, new()
    {
        var endpointBuilder = app.Services.GetRequiredService<IEndpointCollectionBuilder>();
        
        // Create a placeholder handler - actual execution will go through Mediator
        var handler = new Action(() => { });
        
        var endpoint = new RouteEndpoint
        {
            RoutePattern = routePattern,
            ParsedRoute = RoutePatternParser.Parse(routePattern),
            Handler = handler,
            Method = handler.Method,
            Description = description,
            CommandType = typeof(TCommand) // Store the command type
        };
        
        endpointBuilder.EndpointCollection.Add(endpoint);
        return app;
    }
    
    /// <summary>
    /// Adds a route that uses a command object returning a response.
    /// </summary>
    /// <typeparam name="TCommand">The command type that implements IRequest&lt;TResponse&gt;</typeparam>
    /// <typeparam name="TResponse">The response type</typeparam>
    /// <param name="app">The Cocona app</param>
    /// <param name="routePattern">The route pattern</param>
    /// <param name="description">Optional description for help text</param>
    public static CoconaApp AddRoute<TCommand, TResponse>(this CoconaApp app, string routePattern, string? description = null)
        where TCommand : IRequest<TResponse>, new()
    {
        var endpointBuilder = app.Services.GetRequiredService<IEndpointCollectionBuilder>();
        
        // Create a placeholder handler - actual execution will go through Mediator
        var handler = new Action(() => { });
        
        var endpoint = new RouteEndpoint
        {
            RoutePattern = routePattern,
            ParsedRoute = RoutePatternParser.Parse(routePattern),
            Handler = handler,
            Method = handler.Method,
            Description = description,
            CommandType = typeof(TCommand) // Store the command type
        };
        
        endpointBuilder.EndpointCollection.Add(endpoint);
        return app;
    }
}