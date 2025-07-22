using Cocona.Command;

namespace TimeWarp.Cocona.Routing.CommandResolver;

/// <summary>
/// A command resolver that tries multiple resolvers in sequence until one succeeds.
/// This allows combining route-based and traditional Cocona command resolution.
/// </summary>
public class CompositeCommandResolver : ICoconaCommandResolver
{
    private readonly IReadOnlyList<ICoconaCommandResolver> _resolvers;
    
    public CompositeCommandResolver(params ICoconaCommandResolver[] resolvers)
    {
        _resolvers = resolvers ?? throw new ArgumentNullException(nameof(resolvers));
    }
    
    public CommandResolverResult ParseAndResolve(CommandCollection commandCollection, IReadOnlyList<string> args)
    {
        foreach (var resolver in _resolvers)
        {
            var result = resolver.ParseAndResolve(commandCollection, args);
            if (result.Success)
            {
                return result;
            }
        }
        
        // No resolver succeeded, return the result from the last resolver
        return _resolvers.Count > 0 
            ? _resolvers[_resolvers.Count - 1].ParseAndResolve(commandCollection, args)
            : new CommandResolverResult(
                success: false,
                commandCollection: commandCollection,
                parsedCommandLine: null,
                matchedCommand: null,
                subCommandStack: null
            );
    }
}