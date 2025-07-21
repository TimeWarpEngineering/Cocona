using Cocona.Routing;
using System.Reflection;

namespace Cocona.Routing;

/// <summary>
/// Default implementation of IEndpointCollectionBuilder.
/// </summary>
public class EndpointCollectionBuilder : IEndpointCollectionBuilder
{
    private readonly EndpointCollection _endpointCollection;
    
    public EndpointCollectionBuilder(EndpointCollection endpointCollection)
    {
        _endpointCollection = endpointCollection ?? throw new ArgumentNullException(nameof(endpointCollection));
    }
    
    public EndpointCollection EndpointCollection => _endpointCollection;
    
    public void AddRoute(string routePattern, Delegate handler)
    {
        AddRoute(routePattern, handler, Array.Empty<object>());
    }
    
    public void AddRoute(string routePattern, Delegate handler, params object[] metadata)
    {
        if (string.IsNullOrWhiteSpace(routePattern))
            throw new ArgumentException("Route pattern cannot be null or empty.", nameof(routePattern));
        
        if (handler == null)
            throw new ArgumentNullException(nameof(handler));
        
        var parsedRoute = RoutePatternParser.Parse(routePattern);
        
        var endpoint = new RouteEndpoint
        {
            RoutePattern = routePattern,
            ParsedRoute = parsedRoute,
            Handler = handler,
            Method = handler.Method,
            Metadata = metadata?.ToList() ?? new List<object>()
        };
        
        _endpointCollection.Add(endpoint);
    }
}