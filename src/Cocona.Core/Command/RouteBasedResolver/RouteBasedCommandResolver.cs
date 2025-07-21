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
        // Examples of args as they come in:
        // 1. ["git", "status"] - Simple command
        // 2. ["git", "commit", "--amend"] - Command with option
        // 3. ["git", "commit", "-m", "Initial commit"] - Command with short option and value
        // 4. ["git", "commit", "--message", "Initial commit"] - Command with long option and value
        // 5. ["git", "branch", "feature-x"] - Command with positional argument
        // 6. ["docker", "run", "-d", "-p", "8080:80", "nginx"] - Multiple options and positional
        // 7. ["npm", "install", "express", "--save-dev"] - Positional followed by option
        // 8. ["kubectl", "get", "pods", "--all-namespaces", "-o", "json"] - Mixed options
        // 9. ["git", "log", "--oneline", "--graph", "--all"] - Multiple flag options
        // 10. ["docker", "exec", "-it", "container-name", "bash"] - Options before positional args
        
        var endpoints = _endpoints.Endpoints;
        
        _console.Error.WriteLine($"[MATCHING] Args: {string.Join(" ", args)} against {endpoints.Count} endpoints");
        
        // Optimization idea: We could build a trie or hash table of route prefixes
        // to quickly narrow down potential matches. For example:
        // - Extract non-option segments: ["git", "branch", "feature-x"] 
        // - Try hash lookups: "git branch feature-x", "git branch", "git"
        // - This would quickly find candidates without checking every endpoint
        
        // For now, we iterate all endpoints (already sorted by specificity)
        // TODO: Consider building a route prefix index for better performance
        
        // Try each endpoint in order (they're already sorted by specificity)
        foreach (var endpoint in endpoints)
        {
            var extractedValues = new Dictionary<string, string>();
            
            // Step 1: Match positional segments
            if (!MatchPositionalSegments(endpoint, args, extractedValues, out int consumedArgs))
            {
                continue;
            }
            
            // Step 2: Check required options (TODO)
            var remainingArgs = args.Skip(consumedArgs).ToList();
            if (!CheckRequiredOptions(endpoint, remainingArgs))
            {
                continue;
            }
            
            // We have a match!
            _console.Error.WriteLine($"[MATCHED] Route: {endpoint.RoutePattern}");
            return (endpoint, extractedValues);
        }
        
        _console.Error.WriteLine("[NO MATCH] No routes matched");
        return null;
    }
    
    private bool MatchPositionalSegments(RouteEndpoint endpoint, IReadOnlyList<string> args, 
        Dictionary<string, string> extractedValues, out int consumedArgs)
    {
        consumedArgs = 0;
        var positionalTemplate = endpoint.ParsedRoute.PositionalTemplate;
        
        // Must have at least as many args as positional segments
        if (args.Count < positionalTemplate.Length)
        {
            return false;
        }
        
        // Try to match each segment
        for (int i = 0; i < positionalTemplate.Length; i++)
        {
            var segment = positionalTemplate[i];
            var arg = args[i];
            
            if (!segment.TryMatch(arg, out var extractedValue))
            {
                return false;
            }
            
            // If a value was extracted, store it
            if (extractedValue != null && segment is ParameterSegment paramSegment)
            {
                extractedValues[paramSegment.Name] = extractedValue;
            }
        }
        
        consumedArgs = positionalTemplate.Length;
        return true;
    }
    
    private bool CheckRequiredOptions(RouteEndpoint endpoint, IReadOnlyList<string> remainingArgs)
    {
        var requiredOptions = endpoint.ParsedRoute.RequiredOptions;
        
        // If no required options, we're good
        if (requiredOptions.Length == 0)
        {
            return true;
        }
        
        // Parse remaining args to identify options
        var presentOptions = new HashSet<string>();
        
        for (int i = 0; i < remainingArgs.Count; i++)
        {
            var arg = remainingArgs[i];
            
            if (arg.StartsWith("--"))
            {
                // Long option
                presentOptions.Add(arg);
                
                // Check if next arg is a value for this option
                if (i + 1 < remainingArgs.Count && !remainingArgs[i + 1].StartsWith("-"))
                {
                    // Skip the value
                    i++;
                }
            }
            else if (arg.StartsWith("-") && arg.Length > 1)
            {
                // Short option(s)
                if (arg.Length == 2)
                {
                    // Single short option like -m
                    presentOptions.Add(arg);
                    
                    // Check if next arg is a value
                    if (i + 1 < remainingArgs.Count && !remainingArgs[i + 1].StartsWith("-"))
                    {
                        i++;
                    }
                }
                else
                {
                    // Multiple short options like -abc
                    for (int j = 1; j < arg.Length; j++)
                    {
                        presentOptions.Add($"-{arg[j]}");
                    }
                }
            }
        }
        
        // Check if all required options are present
        // TODO: Handle option aliases (e.g., -h and --help)
        foreach (var requiredOption in requiredOptions)
        {
            if (!presentOptions.Contains(requiredOption))
            {
                _console.Error.WriteLine($"[NO MATCH] Missing required option: {requiredOption}");
                return false;
            }
        }
        
        return true;
    }
    
    private CommandDescriptor ConvertToCommandDescriptor(RouteEndpoint endpoint, Dictionary<string, string> extractedValues)
    {
        // For testing: Always return a CommandDescriptor that points to the original endpoint's handler
        // but update the name to show what was matched
        var matchInfo = $"Matched: {endpoint.RoutePattern}";
        if (extractedValues.Count > 0)
        {
            matchInfo += $" [Values: {string.Join(", ", extractedValues.Select(kvp => $"{kvp.Key}={kvp.Value}"))}]";
        }
        
        // Log what we matched
        _console.Error.WriteLine($"[ROUTE ECHO] {matchInfo}");
        
        // For now, return a simple descriptor with the original handler
        // This won't work perfectly but will show us if matching is working
        return new CommandDescriptor(
            methodInfo: endpoint.Method,
            target: endpoint.Handler.Target,
            name: "route-echo",
            aliases: Array.Empty<string>(),
            description: matchInfo,
            metadata: Array.Empty<object>(),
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