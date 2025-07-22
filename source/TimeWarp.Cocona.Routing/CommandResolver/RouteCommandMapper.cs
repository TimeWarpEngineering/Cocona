namespace TimeWarp.Cocona.Routing.CommandResolver;

/// <summary>
/// Maps route endpoints to Cocona command descriptors and builds parsed command lines.
/// </summary>
public class RouteCommandMapper
{
    private readonly ITypeConverterRegistry _typeConverterRegistry;
    
    public RouteCommandMapper(ITypeConverterRegistry typeConverterRegistry)
    {
        _typeConverterRegistry = typeConverterRegistry ?? throw new ArgumentNullException(nameof(typeConverterRegistry));
    }
    /// <summary>
    /// Converts a route endpoint and extracted values to a CommandDescriptor.
    /// </summary>
    public CommandDescriptor ConvertToCommandDescriptor(RouteEndpoint endpoint, Dictionary<string, string> extractedValues)
    {
        // For command-based routes, create a special descriptor
        if (endpoint.CommandType != null)
        {
            return ConvertCommandTypeToDescriptor(endpoint, extractedValues);
        }
        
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
                // Get parameter type considering constraints
                var effectiveType = GetEffectiveParameterType(endpoint.ParsedRoute, param);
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
                        optionType: effectiveType,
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
                        argumentType: effectiveType,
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
    
    /// <summary>
    /// Builds a ParsedCommandLine from extracted values and command descriptor.
    /// </summary>
    public ParsedCommandLine BuildParsedCommandLine(CommandDescriptor command, Dictionary<string, string> extractedValues)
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
    
    private Type GetEffectiveParameterType(ParsedRoute parsedRoute, ParameterInfo param)
    {
        // Check if parameter has a type constraint in the route
        var parameterName = param.Name!;
        
        // Look for the parameter in positional template
        foreach (var segment in parsedRoute.PositionalTemplate)
        {
            if (segment is ParameterSegment paramSegment && 
                paramSegment.Name == parameterName && 
                !string.IsNullOrEmpty(paramSegment.Constraint))
            {
                // Get the converter for this constraint
                var converter = _typeConverterRegistry.GetConverterByConstraint(paramSegment.Constraint);
                if (converter != null)
                {
                    return converter.TargetType;
                }
            }
        }
        
        // TODO: Add constraint support for option values when OptionSegment supports it
        
        // No constraint found, use parameter's declared type
        return param.ParameterType;
    }
    
    private CommandDescriptor ConvertCommandTypeToDescriptor(RouteEndpoint endpoint, Dictionary<string, string> extractedValues)
    {
        var commandName = DeriveCommandName(endpoint.ParsedRoute);
        var description = endpoint.Description ?? string.Empty;
        
        // For command types, we need to map route parameters to command properties
        var commandType = endpoint.CommandType!;
        var properties = commandType.GetProperties();
        var parameters = new List<ICommandParameterDescriptor>();
        var options = new List<CommandOptionDescriptor>();
        var arguments = new List<CommandArgumentDescriptor>();
        
        var argumentOrder = 0;
        
        // First, build a set of all parameter names in the route
        var routeParameterNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var segment in endpoint.ParsedRoute.PositionalTemplate)
        {
            if (segment is ParameterSegment paramSegment)
            {
                routeParameterNames.Add(paramSegment.Name);
            }
        }
        foreach (var optionSegment in endpoint.ParsedRoute.OptionSegments)
        {
            if (!string.IsNullOrEmpty(optionSegment.ValueParameterName))
            {
                routeParameterNames.Add(optionSegment.ValueParameterName);
            }
        }
        
        // Map each property to a parameter descriptor if it matches a route parameter
        foreach (var property in properties)
        {
            if (!property.CanWrite)
                continue;
                
            var paramName = property.Name;
            var propertyType = property.PropertyType;
            
            // Check if this property matches a route parameter
            if (routeParameterNames.Contains(paramName))
            {
                // Check for type constraints in the route
                var effectiveType = GetEffectivePropertyType(endpoint.ParsedRoute, paramName, propertyType);
                var isOption = IsParameterAnOption(endpoint.ParsedRoute, paramName);
                
                if (isOption)
                {
                    var shortName = GetOptionShortName(endpoint.ParsedRoute, paramName);
                    var optionDescriptor = new CommandOptionDescriptor(
                        optionType: effectiveType,
                        name: paramName,
                        shortName: shortName,
                        description: string.Empty,
                        defaultValue: CoconaDefaultValue.None,
                        valueName: null,
                        flags: CommandOptionFlags.None,
                        parameterAttributes: Array.Empty<Attribute>()
                    );
                    
                    options.Add(optionDescriptor);
                    parameters.Add(optionDescriptor);
                }
                else
                {
                    var argumentDescriptor = new CommandArgumentDescriptor(
                        argumentType: effectiveType,
                        name: paramName,
                        order: argumentOrder++,
                        description: string.Empty,
                        defaultValue: CoconaDefaultValue.None,
                        parameterAttributes: Array.Empty<Attribute>()
                    );
                    
                    arguments.Add(argumentDescriptor);
                    parameters.Add(argumentDescriptor);
                }
            }
        }
        
        // Create a special method info that represents command execution
        var executeMethod = typeof(CommandExecutor).GetMethod(nameof(CommandExecutor.ExecuteCommandAsync))!;
        
        return new CommandDescriptor(
            methodInfo: executeMethod,
            target: null,
            name: commandName,
            aliases: Array.Empty<string>(),
            description: description,
            metadata: endpoint.Metadata.Append(endpoint.CommandType!).ToArray(),
            parameters: parameters,
            options: options,
            arguments: arguments,
            overloads: Array.Empty<CommandOverloadDescriptor>(),
            optionLikeCommands: Array.Empty<CommandOptionLikeCommandDescriptor>(),
            flags: CommandFlags.None,
            subCommands: null
        );
    }
    
    private Type GetEffectivePropertyType(ParsedRoute parsedRoute, string propertyName, Type propertyType)
    {
        // Look for the property in positional template
        foreach (var segment in parsedRoute.PositionalTemplate)
        {
            if (segment is ParameterSegment paramSegment && 
                string.Equals(paramSegment.Name, propertyName, StringComparison.OrdinalIgnoreCase) && 
                !string.IsNullOrEmpty(paramSegment.Constraint))
            {
                // Get the converter for this constraint
                var converter = _typeConverterRegistry.GetConverterByConstraint(paramSegment.Constraint);
                if (converter != null)
                {
                    return converter.TargetType;
                }
            }
        }
        
        // No constraint found, use property's declared type
        return propertyType;
    }
}