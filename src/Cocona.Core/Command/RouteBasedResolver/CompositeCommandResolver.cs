using Cocona.CommandLine;

namespace Cocona.Command.RouteBasedResolver;

/// <summary>
/// A command resolver that tries multiple resolvers in order.
/// This enables gradual migration from hierarchical to route-based commands.
/// </summary>
public class CompositeCommandResolver : ICoconaCommandResolver
{
    private readonly IEnumerable<ICoconaCommandResolver> _resolvers;
    
    public CompositeCommandResolver(IEnumerable<ICoconaCommandResolver> resolvers)
    {
        _resolvers = resolvers ?? throw new ArgumentNullException(nameof(resolvers));
        
        if (!_resolvers.Any())
        {
            throw new ArgumentException("At least one resolver must be provided", nameof(resolvers));
        }
    }
    
    public CommandResolverResult ParseAndResolve(CommandCollection commandCollection, IReadOnlyList<string> args)
    {
        CommandResolverResult? lastResult = null;
        
        foreach (var resolver in _resolvers)
        {
            var result = resolver.ParseAndResolve(commandCollection, args);
            lastResult = result;
            
            if (result.Success)
            {
                return result;
            }
        }
        
        // Return the last unsuccessful result (which should contain error information)
        return lastResult!.Value;
    }
}