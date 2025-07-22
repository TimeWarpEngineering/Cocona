namespace TimeWarp.Cocona.Routing.CommandResolver;

/// <summary>
/// A command resolver that uses route patterns to match commands.
/// </summary>
public class RouteBasedCommandResolver : ICoconaCommandResolver
{
    private readonly EndpointCollection _endpoints;
    private readonly RouteCommandMapper _mapper;
    
    public RouteBasedCommandResolver(EndpointCollection endpoints)
    {
        _endpoints = endpoints ?? throw new ArgumentNullException(nameof(endpoints));
        _mapper = new RouteCommandMapper();
    }
    
    public CommandResolverResult ParseAndResolve(CommandCollection commandCollection, IReadOnlyList<string> args)
    {
        // Check if help is requested
        if (args.Any(a => a == "--help" || a == "-h"))
        {
            // Create a help command descriptor
            var helpCommand = CreateHelpCommand();
            var parsedCommandLine = new ParsedCommandLine(
                Array.Empty<CommandOption>(),
                Array.Empty<CommandArgument>(),
                Array.Empty<string>()
            );
            
            return new CommandResolverResult(
                success: true,
                commandCollection: commandCollection,
                parsedCommandLine: parsedCommandLine,
                matchedCommand: helpCommand,
                subCommandStack: Array.Empty<CommandDescriptor>()
            );
        }
        
        // Try to match against route endpoints
        var matchResult = MatchRoute(args);
        
        if (matchResult != null)
        {
            var (endpoint, extractedValues) = matchResult.Value;
            
            // Convert the matched endpoint to a CommandDescriptor for compatibility
            var commandDescriptor = _mapper.ConvertToCommandDescriptor(endpoint, extractedValues);
            
            // Build ParsedCommandLine from our extracted values
            var parsedCommandLine = _mapper.BuildParsedCommandLine(commandDescriptor, extractedValues);
            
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
            
            // Step 2: Check required options and extract their values
            var remainingArgs = args.Skip(consumedArgs).ToList();
            if (!CheckRequiredOptions(endpoint, remainingArgs, extractedValues))
            {
                continue;
            }
            
            // We have a match!
            return (endpoint, extractedValues);
        }
        
        return null;
    }
    
    private bool MatchPositionalSegments(RouteEndpoint endpoint, IReadOnlyList<string> args, 
        Dictionary<string, string> extractedValues, out int consumedArgs)
    {
        consumedArgs = 0;
        var template = endpoint.ParsedRoute.PositionalTemplate;
        
        // Match each segment in the template
        for (int i = 0; i < template.Length; i++)
        {
            var segment = template[i];
            
            // For catch-all segment (must be last), consume all remaining
            if (segment is ParameterSegment param && param.IsCatchAll)
            {
                consumedArgs = args.Count;
                if (i < args.Count)
                {
                    extractedValues[param.Name] = string.Join(" ", args.Skip(i));
                }
                return true;
            }
            
            // Regular segment matching
            if (i >= args.Count || args[i].StartsWith("-"))
                return false; // Not enough args or hit an option
            
            if (!segment.TryMatch(args[i], out var value))
                return false;
            
            if (value != null && segment is ParameterSegment ps)
                extractedValues[ps.Name] = value;
            
            consumedArgs++;
        }
        
        return true;
    }
    
    private bool CheckRequiredOptions(RouteEndpoint endpoint, IReadOnlyList<string> remainingArgs,
        Dictionary<string, string> extractedValues)
    {
        var optionSegments = endpoint.ParsedRoute.OptionSegments;
        
        // If no required options, we're good
        if (optionSegments.Length == 0)
            return true;
        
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
                return false;
            }
        }
        
        return true;
    }
    
    private CommandDescriptor CreateHelpCommand()
    {
        // Create a delegate that shows help
        Action showHelp = () =>
        {
            var helpProvider = new RouteHelpProvider(_endpoints);
            helpProvider.ShowHelp();
        };
        
        // Create a command descriptor for the help command
        return new CommandDescriptor(
            methodInfo: showHelp.Method,
            target: showHelp.Target,
            name: "help",
            aliases: Array.Empty<string>(),
            description: "Show help for all available routes",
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