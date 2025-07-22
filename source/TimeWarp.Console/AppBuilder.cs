using Microsoft.Extensions.DependencyInjection;
using TimeWarp.Console.Endpoints;
using TimeWarp.Console.Parsing;
using TimeWarp.Mediator;

namespace TimeWarp.Console;

/// <summary>
/// Builder for configuring a TimeWarp.Console application.
/// </summary>
public class AppBuilder
{
    private readonly ServiceCollection _services = new();
    private readonly EndpointCollection _endpoints = new();
    
    public IServiceCollection Services => _services;
    
    public AppBuilder()
    {
        // Add default services
        _services.AddTimeWarpConsole();
        _services.AddSingleton(_endpoints);
    }
    
    /// <summary>
    /// Adds a delegate-based route.
    /// </summary>
    public AppBuilder AddRoute(string pattern, Action handler, string? description = null)
    {
        var endpoint = new RouteEndpoint
        {
            RoutePattern = pattern,
            ParsedRoute = RoutePatternParser.Parse(pattern),
            Handler = handler,
            Method = handler.Method,
            Description = description
        };
        
        _endpoints.Add(endpoint);
        return this;
    }
    
    /// <summary>
    /// Adds a delegate-based route with parameters.
    /// </summary>
    public AppBuilder AddRoute<T>(string pattern, Action<T> handler, string? description = null)
    {
        var endpoint = new RouteEndpoint
        {
            RoutePattern = pattern,
            ParsedRoute = RoutePatternParser.Parse(pattern),
            Handler = handler,
            Method = handler.Method,
            Description = description
        };
        
        _endpoints.Add(endpoint);
        return this;
    }
    
    /// <summary>
    /// Adds a Mediator command-based route.
    /// </summary>
    public AppBuilder AddRoute<TCommand>(string pattern, string? description = null)
        where TCommand : IRequest, new()
    {
        var endpoint = new RouteEndpoint
        {
            RoutePattern = pattern,
            ParsedRoute = RoutePatternParser.Parse(pattern),
            Handler = new Action(() => { }), // Placeholder
            Method = typeof(Action).GetMethod("Invoke")!,
            Description = description,
            CommandType = typeof(TCommand)
        };
        
        _endpoints.Add(endpoint);
        return this;
    }
    
    /// <summary>
    /// Adds a Mediator command-based route with response.
    /// </summary>
    public AppBuilder AddRoute<TCommand, TResponse>(string pattern, string? description = null)
        where TCommand : IRequest<TResponse>, new()
    {
        var endpoint = new RouteEndpoint
        {
            RoutePattern = pattern,
            ParsedRoute = RoutePatternParser.Parse(pattern),
            Handler = new Action(() => { }), // Placeholder
            Method = typeof(Action).GetMethod("Invoke")!,
            Description = description,
            CommandType = typeof(TCommand)
        };
        
        _endpoints.Add(endpoint);
        return this;
    }
    
    /// <summary>
    /// Builds the service provider and returns a runnable app.
    /// </summary>
    public TimeWarpApp Build()
    {
        var serviceProvider = _services.BuildServiceProvider();
        return new TimeWarpApp(serviceProvider);
    }
}

/// <summary>
/// A built TimeWarp.Console application.
/// </summary>
public class TimeWarpApp
{
    private readonly IServiceProvider _serviceProvider;
    
    public IServiceProvider Services => _serviceProvider;
    
    public TimeWarpApp(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }
    
    public async Task<int> RunAsync(string[] args)
    {
        var cli = _serviceProvider.GetRequiredService<TimeWarpCli>();
        return await cli.RunAsync(args);
    }
}