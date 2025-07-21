using Cocona.CommandLine;

namespace Cocona.Command.RouteBasedResolver;

/// <summary>
/// A command resolver that uses route patterns to match commands.
/// This is a stub implementation that always returns unsuccessful results.
/// </summary>
public class RouteBasedCommandResolver : ICoconaCommandResolver
{
    public CommandResolverResult ParseAndResolve(CommandCollection commandCollection, IReadOnlyList<string> args)
    {
        // TODO: Implement route-based matching logic
        // For now, always return unsuccessful so the composite resolver
        // will fall back to the traditional resolver
        
        return new CommandResolverResult(
            success: false,
            commandCollection: commandCollection,
            parsedCommandLine: null,
            matchedCommand: null,
            subCommandStack: null
        );
    }
}