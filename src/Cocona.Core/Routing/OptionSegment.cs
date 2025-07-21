namespace Cocona.Routing;

/// <summary>
/// Represents an option segment in a route pattern that must be matched.
/// </summary>
public class OptionSegment : RouteSegment
{
    /// <summary>
    /// Gets the option name (e.g., "--amend" or "-m").
    /// </summary>
    public string Name { get; }
    
    /// <summary>
    /// Gets whether this option expects a value.
    /// </summary>
    public bool ExpectsValue { get; }
    
    /// <summary>
    /// Gets the parameter name for the option value, if any.
    /// </summary>
    public string? ValueParameterName { get; }
    
    public OptionSegment(string name, bool expectsValue = false, string? valueParameterName = null)
    {
        Name = name ?? throw new ArgumentNullException(nameof(name));
        ExpectsValue = expectsValue;
        ValueParameterName = valueParameterName;
    }
    
    public override bool TryMatch(string arg, out string? extractedValue)
    {
        extractedValue = null;
        
        // Direct match for long options
        if (Name.StartsWith("--"))
        {
            return arg == Name;
        }
        
        // For short options, check both direct match and grouped options
        if (Name.StartsWith("-") && Name.Length == 2)
        {
            // Direct match: -m
            if (arg == Name)
            {
                return true;
            }
            
            // Grouped match: -abc contains -a
            if (arg.StartsWith("-") && arg.Length > 2 && !arg.StartsWith("--"))
            {
                var shortOption = Name[1];
                return arg.Contains(shortOption);
            }
        }
        
        return false;
    }
    
    public override string ToDisplayString() => Name;
}