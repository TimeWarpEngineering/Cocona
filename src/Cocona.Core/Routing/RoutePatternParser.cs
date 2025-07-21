using System.Text.RegularExpressions;

namespace Cocona.Routing;

/// <summary>
/// Parses route pattern strings into ParsedRoute objects.
/// </summary>
public static class RoutePatternParser
{
    private static readonly Regex ParameterRegex = new(@"\{(\*)?([^}:]+)(:([^}]+))?\}", RegexOptions.Compiled);
    
    /// <summary>
    /// Parses a route pattern string into a ParsedRoute object.
    /// </summary>
    /// <param name="routePattern">The route pattern to parse (e.g., "git commit --amend").</param>
    /// <returns>A parsed representation of the route.</returns>
    public static ParsedRoute Parse(string routePattern)
    {
        if (string.IsNullOrWhiteSpace(routePattern))
            throw new ArgumentException("Route pattern cannot be null or empty.", nameof(routePattern));
        
        var parts = routePattern.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var segments = new List<RouteSegment>();
        var requiredOptions = new List<string>();
        var optionSegments = new List<OptionSegment>();
        var parameters = new Dictionary<string, RouteParameter>();
        var hasCatchAll = false;
        string? catchAllParameterName = null;
        var specificity = 0;
        
        for (int i = 0; i < parts.Length; i++)
        {
            var part = parts[i];
            
            if (part.StartsWith("--") || part.StartsWith("-"))
            {
                // This is an option
                requiredOptions.Add(part);
                specificity += 10; // Options increase specificity
                
                // Check if next part is a parameter for this option
                bool expectsValue = false;
                string? valueParameterName = null;
                
                if (i + 1 < parts.Length && parts[i + 1].StartsWith("{"))
                {
                    expectsValue = true;
                    i++; // Move to parameter
                    var paramMatch = ParameterRegex.Match(parts[i]);
                    if (paramMatch.Success)
                    {
                        var paramName = paramMatch.Groups[2].Value;
                        var isCatchAll = paramMatch.Groups[1].Value == "*";
                        var typeConstraint = paramMatch.Groups[4].Value;
                        
                        valueParameterName = paramName;
                        parameters[paramName] = new RouteParameter
                        {
                            Name = paramName,
                            AssociatedOption = part,
                            TypeConstraint = string.IsNullOrEmpty(typeConstraint) ? null : typeConstraint
                        };
                        
                        if (isCatchAll)
                        {
                            hasCatchAll = true;
                            catchAllParameterName = paramName;
                        }
                        else
                        {
                            specificity += 5; // Option parameters increase specificity
                        }
                    }
                }
                
                // Add option segment
                optionSegments.Add(new OptionSegment(part, expectsValue, valueParameterName));
            }
            else if (part.StartsWith("{"))
            {
                // This is a positional parameter
                var paramMatch = ParameterRegex.Match(part);
                if (paramMatch.Success)
                {
                    var paramName = paramMatch.Groups[2].Value;
                    var isCatchAll = paramMatch.Groups[1].Value == "*";
                    var typeConstraint = paramMatch.Groups[4].Value;
                    
                    parameters[paramName] = new RouteParameter
                    {
                        Name = paramName,
                        Position = segments.Count,
                        TypeConstraint = string.IsNullOrEmpty(typeConstraint) ? null : typeConstraint
                    };
                    
                    if (isCatchAll)
                    {
                        hasCatchAll = true;
                        catchAllParameterName = paramName;
                        // Catch-all reduces specificity
                        specificity -= 20;
                        
                        // Add catch-all as a parameter segment
                        segments.Add(new ParameterSegment(paramName, isCatchAll: true, typeConstraint));
                    }
                    else
                    {
                        // Add regular parameter segment
                        segments.Add(new ParameterSegment(paramName, isCatchAll: false, typeConstraint));
                        specificity += 2; // Positional parameters slightly increase specificity
                    }
                }
            }
            else
            {
                // This is a literal segment
                segments.Add(new LiteralSegment(part));
                specificity += 15; // Literal segments greatly increase specificity
            }
        }
        
        return new ParsedRoute
        {
            PositionalTemplate = segments.ToArray(),
            RequiredOptions = requiredOptions.ToArray(),
            OptionSegments = optionSegments.ToArray(),
            Parameters = parameters,
            HasCatchAll = hasCatchAll,
            CatchAllParameterName = catchAllParameterName,
            Specificity = specificity
        };
    }
}