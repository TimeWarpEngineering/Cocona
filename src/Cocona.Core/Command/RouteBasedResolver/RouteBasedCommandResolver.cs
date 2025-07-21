using Cocona.Application;
using Cocona.CommandLine;
using Cocona.Routing;
using System.Reflection;

namespace Cocona.Command.RouteBasedResolver;

/// <summary>
/// A command resolver that uses route patterns to match commands.
/// </summary>
public class RouteBasedCommandResolver : ICoconaCommandResolver
{
    private readonly EndpointCollection _endpoints;
    private readonly ICoconaCommandLineParser _commandLineParser;
    private readonly ICoconaConsoleProvider _console;
    
    public RouteBasedCommandResolver(EndpointCollection endpoints, ICoconaCommandLineParser commandLineParser, ICoconaConsoleProvider console)
    {
        _endpoints = endpoints ?? throw new ArgumentNullException(nameof(endpoints));
        _commandLineParser = commandLineParser ?? throw new ArgumentNullException(nameof(commandLineParser));
        _console = console ?? throw new ArgumentNullException(nameof(console));
    }
    
    public CommandResolverResult ParseAndResolve(CommandCollection commandCollection, IReadOnlyList<string> args)
    {
        // Try to match against route endpoints
        var matchResult = MatchRoute(args);
        
        if (matchResult != null)
        {
            // Convert the matched endpoint to a CommandDescriptor for compatibility
            var commandDescriptor = ConvertToCommandDescriptor(matchResult.Value.endpoint, matchResult.Value.extractedValues);
            
            // Parse the command line for the matched command
            var parsedCommandLine = _commandLineParser.ParseCommand(args, commandDescriptor.Options, commandDescriptor.Arguments);
            
            return new CommandResolverResult(
                success: true,
                commandCollection: commandCollection,
                parsedCommandLine: parsedCommandLine,
                matchedCommand: commandDescriptor,
                subCommandStack: Array.Empty<CommandDescriptor>()
            );
        }
        
        // No route matched, return unsuccessful
        return new CommandResolverResult(
            success: false,
            commandCollection: commandCollection,
            parsedCommandLine: null,
            matchedCommand: null,
            subCommandStack: null
        );
    }
    
    private (RouteEndpoint endpoint, Dictionary<string, string> extractedValues)? MatchRoute(IReadOnlyList<string> args)
    {
        // TODO: Implement actual route matching logic
        // For now, just return the first endpoint if we have any (match everything)
        var endpoints = _endpoints.Endpoints;
        
        // Debug output using ICoconaConsoleProvider
        _console.Error.WriteLine($"[DEBUG] Total endpoints: {endpoints.Count}");
        _console.Error.WriteLine($"[DEBUG] Args: {string.Join(" ", args)}");
        
        // List all endpoints to see the order
        for (int i = 0; i < endpoints.Count && i < 5; i++)
        {
            _console.Error.WriteLine($"[DEBUG] Endpoint[{i}]: {endpoints[i].RoutePattern} (specificity: {endpoints[i].ParsedRoute.Specificity})");
        }
        
        if (endpoints.Count > 0)
        {
            // For testing: find the "git status" endpoint specifically
            var gitStatusEndpoint = endpoints.FirstOrDefault(e => e.RoutePattern == "git status");
            if (gitStatusEndpoint != null)
            {
                _console.Error.WriteLine($"[DEBUG] Found and returning git status endpoint!");
                return (gitStatusEndpoint, new Dictionary<string, string>());
            }
            
            // Otherwise return first endpoint
            _console.Error.WriteLine($"[DEBUG] Returning first endpoint: {endpoints[0].RoutePattern}");
            return (endpoints[0], new Dictionary<string, string>());
        }
        
        return null;
    }
    
    private CommandDescriptor ConvertToCommandDescriptor(RouteEndpoint endpoint, Dictionary<string, string> extractedValues)
    {
        // Simple conversion just to test the flow
        var method = endpoint.Method;
        var name = "route-command"; // Simple name for now
        
        return new CommandDescriptor(
            methodInfo: method,
            target: endpoint.Handler.Target,
            name: name,
            aliases: Array.Empty<string>(),
            description: endpoint.Description ?? "",
            metadata: endpoint.Metadata,
            parameters: Array.Empty<ICommandParameterDescriptor>(),
            options: Array.Empty<CommandOptionDescriptor>(),
            arguments: Array.Empty<CommandArgumentDescriptor>(),
            overloads: Array.Empty<CommandOverloadDescriptor>(),
            optionLikeCommands: Array.Empty<CommandOptionLikeCommandDescriptor>(),
            flags: CommandFlags.None,
            subCommands: null
        );
    }
}