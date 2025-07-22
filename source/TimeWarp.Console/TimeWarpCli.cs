using Microsoft.Extensions.DependencyInjection;
using TimeWarp.Console.CommandResolver;
using TimeWarp.Console.Endpoints;

namespace TimeWarp.Console;

/// <summary>
/// A simple CLI runner that matches routes and executes through Mediator.
/// No complex middleware, no convoluted abstractions - just route matching and Mediator.
/// </summary>
public class TimeWarpCli
{
    private readonly IServiceProvider _serviceProvider;
    private readonly EndpointCollection _endpoints;
    private readonly RouteBasedCommandResolver _resolver;
    
    public TimeWarpCli(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
        _endpoints = serviceProvider.GetRequiredService<EndpointCollection>();
        
        var typeConverterRegistry = serviceProvider.GetRequiredService<ITypeConverterRegistry>();
        _resolver = new RouteBasedCommandResolver(_endpoints, typeConverterRegistry);
    }
    
    public async Task<int> RunAsync(string[] args)
    {
        try
        {
            // Parse and match route
            var result = _resolver.Resolve(args);
            
            if (!result.Success || result.MatchedEndpoint == null)
            {
                System.Console.Error.WriteLine(result.ErrorMessage ?? "No matching command found.");
                ShowAvailableCommands();
                return 1;
            }
            
            // Check if this is a Mediator command
            var commandType = result.MatchedEndpoint.CommandType;
            
            if (commandType != null && IsMediatrCommand(commandType))
            {
                // Execute through Mediator
                return await ExecuteMediatrCommand(commandType, result);
            }
            else
            {
                // Execute delegate directly
                return await ExecuteDelegate(result);
            }
        }
        catch (Exception ex)
        {
            System.Console.Error.WriteLine($"Error: {ex.Message}");
            return 1;
        }
    }
    
    private bool IsMediatrCommand(Type type)
    {
        return type.GetInterfaces().Any(i => 
            i.IsGenericType && i.GetGenericTypeDefinition() == typeof(TimeWarp.Mediator.IRequest<>) ||
            i == typeof(TimeWarp.Mediator.IRequest));
    }
    
    private async Task<int> ExecuteMediatrCommand(Type commandType, ResolverResult result)
    {
        var commandExecutor = _serviceProvider.GetRequiredService<CommandExecutor>();
        
        // Execute through Mediator
        var response = await commandExecutor.ExecuteCommandAsync(
            commandType, 
            result.ExtractedValues, 
            CancellationToken.None);
        
        // Display the result
        CommandExecutor.DisplayResponse(response);
        
        return 0;
    }
    
    private Task<int> ExecuteDelegate(ResolverResult result)
    {
        // For now, just execute parameterless delegates
        // We can add parameter binding later if needed
        if (result.MatchedEndpoint?.Handler is Delegate del)
        {
            if (del.Method.GetParameters().Length == 0)
            {
                del.DynamicInvoke();
                return Task.FromResult(0);
            }
            else
            {
                // TODO: Add parameter binding for delegates
                System.Console.Error.WriteLine("Delegate parameter binding not yet implemented");
                return Task.FromResult(1);
            }
        }
        
        return Task.FromResult(1);
    }
    
    private void ShowAvailableCommands()
    {
        System.Console.WriteLine("\nAvailable commands:");
        foreach (var endpoint in _endpoints)
        {
            System.Console.WriteLine($"  {endpoint.RoutePattern}  {endpoint.Description ?? ""}");
        }
    }
}