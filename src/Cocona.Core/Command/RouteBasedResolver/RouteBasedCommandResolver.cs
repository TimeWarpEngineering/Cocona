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
    
    public RouteBasedCommandResolver(EndpointCollection endpoints)
    {
        _endpoints = endpoints ?? throw new ArgumentNullException(nameof(endpoints));
    }
    
    public CommandResolverResult ParseAndResolve(CommandCollection commandCollection, IReadOnlyList<string> args)
    {
        // Try to match against route endpoints
        var matchResult = MatchRoute(args);
        
        if (matchResult != null)
        {
            var (endpoint, extractedValues) = matchResult.Value;
            
            // Convert the matched endpoint to a CommandDescriptor for compatibility
            var commandDescriptor = ConvertToCommandDescriptor(endpoint, extractedValues);
            
            // Build ParsedCommandLine from our extracted values
            var parsedCommandLine = BuildParsedCommandLine(commandDescriptor, extractedValues, args);
            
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
    
    private CommandDescriptor ConvertToCommandDescriptor(RouteEndpoint endpoint, Dictionary<string, string> extractedValues)
    {
        // Extract command name from route pattern
        var commandName = DeriveCommandName(endpoint.ParsedRoute);
        var description = endpoint.Description ?? string.Empty;
        
        
        // Get method parameters
        var methodParams = endpoint.Method.GetParameters();
        var parameters = new List<ICommandParameterDescriptor>();
        var options = new List<CommandOptionDescriptor>();
        var arguments = new List<CommandArgumentDescriptor>();
        
        // Build parameter descriptors based on method signature and route pattern
        var argumentOrder = 0;
        foreach (var param in methodParams)
        {
            // Check if this parameter matches an extracted value
            if (extractedValues.ContainsKey(param.Name!))
            {
                // Determine if this is an option or argument based on the route pattern
                var isOption = IsParameterAnOption(endpoint.ParsedRoute, param.Name!);
                
                if (isOption)
                {
                    // Create option descriptor
                    var optionName = param.Name!;
                    var shortName = GetOptionShortName(endpoint.ParsedRoute, optionName);
                    var defaultValue = param.HasDefaultValue 
                        ? new CoconaDefaultValue(param.DefaultValue) 
                        : CoconaDefaultValue.None;
                    
                    var optionDescriptor = new CommandOptionDescriptor(
                        optionType: param.ParameterType,
                        name: optionName,
                        shortName: shortName,
                        description: string.Empty,
                        defaultValue: defaultValue,
                        valueName: null,
                        flags: CommandOptionFlags.None,
                        parameterAttributes: Array.Empty<Attribute>()
                    );
                    
                    options.Add(optionDescriptor);
                    parameters.Add(optionDescriptor);
                }
                else
                {
                    // Create argument descriptor
                    var defaultValue = param.HasDefaultValue 
                        ? new CoconaDefaultValue(param.DefaultValue) 
                        : CoconaDefaultValue.None;
                    
                    var argumentDescriptor = new CommandArgumentDescriptor(
                        argumentType: param.ParameterType,
                        name: param.Name!,
                        order: argumentOrder++,
                        description: string.Empty,
                        defaultValue: defaultValue,
                        parameterAttributes: Array.Empty<Attribute>()
                    );
                    
                    arguments.Add(argumentDescriptor);
                    parameters.Add(argumentDescriptor);
                }
            }
            else if (IsServiceParameter(param))
            {
                // Service parameters are injected from DI
                var serviceDescriptor = new CommandServiceParameterDescriptor(
                    serviceType: param.ParameterType,
                    name: param.Name!
                );
                parameters.Add(serviceDescriptor);
            }
        }
        
        return new CommandDescriptor(
            methodInfo: endpoint.Method,
            target: endpoint.Handler.Target,
            name: commandName,
            aliases: Array.Empty<string>(),
            description: description,
            metadata: endpoint.Metadata,
            parameters: parameters,
            options: options,
            arguments: arguments,
            overloads: Array.Empty<CommandOverloadDescriptor>(),
            optionLikeCommands: Array.Empty<CommandOptionLikeCommandDescriptor>(),
            flags: CommandFlags.None,
            subCommands: null
        );
    }
    
    private string DeriveCommandName(ParsedRoute parsedRoute)
    {
        // Extract command name from the first literal segments in positional template
        var nameParts = new List<string>();
        
        foreach (var segment in parsedRoute.PositionalTemplate)
        {
            if (segment is LiteralSegment literal)
            {
                nameParts.Add(literal.Value);
            }
            else if (segment is ParameterSegment)
            {
                // Stop at first parameter
                break;
            }
        }
        
        // Join parts with hyphen (e.g., "git status" -> "git-status")
        return string.Join("-", nameParts).ToLowerInvariant();
    }
    
    private bool IsParameterAnOption(ParsedRoute parsedRoute, string parameterName)
    {
        // Check if this parameter is associated with an option in the route
        foreach (var option in parsedRoute.OptionSegments)
        {
            if (option.ValueParameterName == parameterName)
            {
                return true;
            }
        }
        return false;
    }
    
    private IReadOnlyList<char> GetOptionShortName(ParsedRoute parsedRoute, string parameterName)
    {
        // Find short name for this option parameter
        foreach (var option in parsedRoute.OptionSegments)
        {
            if (option.ValueParameterName == parameterName)
            {
                return !string.IsNullOrEmpty(option.ShortAlias) && option.ShortAlias.Length > 1
                    ? new[] { option.ShortAlias[1] }  // Extract char after '-'
                    : Array.Empty<char>();
            }
        }
        return Array.Empty<char>();
    }
    
    private bool IsServiceParameter(ParameterInfo parameter)
    {
        // Simple heuristic: if it's not a common value type and not string/array, 
        // it's likely a service. This could be improved with more sophisticated logic.
        var type = parameter.ParameterType;
        
        if (type.IsPrimitive || type == typeof(string) || type == typeof(decimal) || 
            type == typeof(DateTime) || type == typeof(DateTimeOffset) || type == typeof(Guid) ||
            type.IsArray || (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Nullable<>)))
        {
            return false;
        }
        
        // If the parameter has a default value that's not null, it's probably not a service
        if (parameter.HasDefaultValue && parameter.DefaultValue != null)
        {
            return false;
        }
        
        return true;
    }
    
    private ParsedCommandLine BuildParsedCommandLine(CommandDescriptor command, Dictionary<string, string> extractedValues, IReadOnlyList<string> args)
    {
        var options = new List<CommandOption>();
        var arguments = new List<CommandArgument>();
        
        // Build CommandOptions from extracted option values
        foreach (var option in command.Options)
        {
            if (extractedValues.TryGetValue(option.Name, out var value))
            {
                options.Add(new CommandOption(option, value, 0));
            }
        }
        
        // Build CommandArguments from extracted argument values
        foreach (var argument in command.Arguments)
        {
            if (extractedValues.TryGetValue(argument.Name, out var value))
            {
                // For array arguments (catch-all), split the value
                if (argument.IsEnumerableLike && value.Contains(' '))
                {
                    // Add each part as a separate argument
                    var parts = value.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    for (int i = 0; i < parts.Length; i++)
                    {
                        arguments.Add(new CommandArgument(parts[i], argument.Order + i));
                    }
                }
                else
                {
                    arguments.Add(new CommandArgument(value, argument.Order));
                }
            }
        }
        
        // Sort arguments by position to ensure correct order
        arguments.Sort((a, b) => a.Position.CompareTo(b.Position));
        
        return new ParsedCommandLine(options, arguments, Array.Empty<string>());
    }
}