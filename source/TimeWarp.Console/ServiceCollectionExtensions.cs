using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TimeWarp.Console.CommandResolver;
using TimeWarp.Console.Endpoints;
using TimeWarp.Console.TypeConversion;

namespace TimeWarp.Console;

/// <summary>
/// Extension methods for configuring TimeWarp.Console.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds TimeWarp.Console services to the service collection.
    /// </summary>
    public static IServiceCollection AddTimeWarpConsole(this IServiceCollection services)
    {
        // Register the endpoint collection as a singleton
        services.TryAddSingleton<EndpointCollection>();
        services.TryAddSingleton<IEndpointCollectionBuilder, DefaultEndpointCollectionBuilder>();
        
        // Register type conversion
        services.TryAddSingleton<ITypeConverterRegistry, TypeConverterRegistry>();
        
        // Register command executor for Mediator integration
        services.TryAddSingleton<CommandExecutor>();
        
        // Register the CLI
        services.TryAddSingleton<TimeWarpCli>();
        
        return services;
    }
}