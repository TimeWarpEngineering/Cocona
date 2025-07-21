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
        foreach (var ep in endpoints)
        {
            _console.Error.WriteLine($"  Route: {ep.RoutePattern}");
            _console.Error.WriteLine($"    Positional: [{string.Join(", ", ep.ParsedRoute.PositionalTemplate.Select(s => s.ToDisplayString()))}]");
            _console.Error.WriteLine($"    Options: [{string.Join(", ", ep.ParsedRoute.OptionSegments.Select(s => s.ToDisplayString()))}]");
        }
        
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
            _console.Error.WriteLine($"[TRYING] Route: {endpoint.RoutePattern}");
            var extractedValues = new Dictionary<string, string>();
            
            // Step 1: Match positional segments
            if (!MatchPositionalSegments(endpoint, args, extractedValues, out int consumedArgs))
            {
                _console.Error.WriteLine($"  Failed at positional matching");
                continue;
            }
            _console.Error.WriteLine($"  Positional matched, consumed {consumedArgs} args");
            
            // Step 2: Check required options and extract their values
            var remainingArgs = args.Skip(consumedArgs).ToList();
            if (!CheckRequiredOptions(endpoint, remainingArgs, extractedValues))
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
        
        // Check if this route has a catch-all
        var hasCatchAll = endpoint.ParsedRoute.HasCatchAll;
        
        // Check minimum required args
        if (args.Count < endpoint.ParsedRoute.MinimumRequiredArgs)
        {
            return false;
        }
        
        // Count how many positional args we have (non-option args)
        var positionalArgCount = 0;
        for (int i = 0; i < args.Count; i++)
        {
            if (!args[i].StartsWith("-"))
            {
                positionalArgCount++;
            }
            else
            {
                // Found an option, rest are options/values
                break;
            }
        }
        
        // For non-catch-all routes, we need exact number of positional args
        if (!hasCatchAll && positionalArgCount != positionalTemplate.Length)
        {
            return false;
        }
        
        // Match non-catch-all segments
        var segmentsToMatch = hasCatchAll ? positionalTemplate.Length - 1 : positionalTemplate.Length;
        for (int i = 0; i < segmentsToMatch; i++)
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
        
        // Handle catch-all segment
        if (hasCatchAll)
        {
            var catchAllSegment = (ParameterSegment)positionalTemplate[positionalTemplate.Length - 1];
            var catchAllArgs = new List<string>();
            
            // Collect all remaining args (including options)
            for (int i = segmentsToMatch; i < args.Count; i++)
            {
                catchAllArgs.Add(args[i]);
            }
            
            // Store catch-all args as space-joined string
            if (catchAllArgs.Count > 0)
            {
                extractedValues[catchAllSegment.Name] = string.Join(" ", catchAllArgs);
            }
            
            consumedArgs = args.Count; // Catch-all consumes everything
        }
        else
        {
            // For non-catch-all, only consume positional args
            consumedArgs = positionalTemplate.Length;
        }
        
        return true;
    }
    
    private bool CheckRequiredOptions(RouteEndpoint endpoint, IReadOnlyList<string> remainingArgs,
        Dictionary<string, string> extractedValues)
    {
        var optionSegments = endpoint.ParsedRoute.OptionSegments;
        
        // If no required options, we're good
        if (optionSegments.Length == 0)
        {
            return true;
        }
        
        // Check each required option segment
        foreach (var optionSegment in optionSegments)
        {
            bool found = false;
            
            // Look through remaining args for this option
            for (int i = 0; i < remainingArgs.Count; i++)
            {
                var arg = remainingArgs[i];
                
                if (optionSegment.TryMatch(arg, out _))
                {
                    found = true;
                    
                    // If this option expects a value, verify one exists and extract it
                    if (optionSegment.ExpectsValue)
                    {
                        if (i + 1 >= remainingArgs.Count || remainingArgs[i + 1].StartsWith("-"))
                        {
                            _console.Error.WriteLine($"[NO MATCH] Option {optionSegment.Name} requires a value");
                            return false;
                        }
                        
                        // Extract the option value
                        if (optionSegment.ValueParameterName != null)
                        {
                            extractedValues[optionSegment.ValueParameterName] = remainingArgs[i + 1];
                        }
                    }
                    
                    break;
                }
            }
            
            if (!found)
            {
                _console.Error.WriteLine($"[NO MATCH] Missing required option: {optionSegment.Name}");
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