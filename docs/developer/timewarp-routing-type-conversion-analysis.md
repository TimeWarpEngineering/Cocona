# TimeWarp.Cocona.Routing - Type Conversion Analysis

*Created: 2025-07-22*

## Executive Summary

This document analyzes how to implement type conversion and constraints for TimeWarp.Cocona.Routing, enabling routes like `{id:int}` and `{date:datetime}`. We'll build our own type system independent of Cocona to support our eventual goal of a complete rewrite.

## Current State

Currently, all route parameters are strings:

```csharp
// Handler expects int, but count is always a string!
app.AddRoute("repeat {count} {message}", (int count, string message) => 
{
    // This fails at runtime - count is actually a string
    for (int i = 0; i < count; i++) 
    {
        Console.WriteLine(message);
    }
});
```

## Proposed Solution: Route Type Constraints

### 1. Constraint Syntax

Support type constraints directly in route patterns:

```csharp
// Basic types
app.AddRoute("user {id:int}", (int id) => GetUser(id));
app.AddRoute("delay {seconds:double}", (double seconds) => Delay(seconds));
app.AddRoute("enable {flag:bool}", (bool flag) => SetEnabled(flag));

// Date/time types  
app.AddRoute("schedule {when:datetime}", (DateTime when) => Schedule(when));
app.AddRoute("remind {time:timespan}", (TimeSpan time) => SetReminder(time));

// Other common types
app.AddRoute("item {id:guid}", (Guid id) => GetItem(id));
app.AddRoute("port {number:long}", (long number) => SetPort(number));

// Enums (future)
app.AddRoute("log {level:enum}", (LogLevel level) => SetLogLevel(level));
```

### 2. Supported Type Constraints

Initial implementation should support:

| Constraint | Type | Examples | Notes |
|------------|------|----------|-------|
| `:int` | `int` | 42, -17, 0 | 32-bit signed integer |
| `:long` | `long` | 9223372036854775807 | 64-bit signed integer |
| `:double` | `double` | 3.14, -0.5, 1.23e4 | Double precision float |
| `:decimal` | `decimal` | 79.99, 0.001 | Precise decimal |
| `:bool` | `bool` | true, false, 1, 0, yes, no | Case-insensitive |
| `:guid` | `Guid` | 550e8400-e29b-41d4-a716-446655440000 | Standard GUID formats |
| `:datetime` | `DateTime` | 2023-12-25, 2023-12-25T10:30:00 | ISO 8601 |
| `:timespan` | `TimeSpan` | 1:30:00, 00:00:30, 1.05:00:00 | Standard TimeSpan formats |

## Architecture Design

### Type Converter System

```csharp
// Base interface for all type converters
public interface IRouteTypeConverter
{
    Type TargetType { get; }
    string ConstraintName { get; }
    bool TryConvert(string value, out object? result);
}

// Concrete converter example
public class IntTypeConverter : IRouteTypeConverter
{
    public Type TargetType => typeof(int);
    public string ConstraintName => "int";
    
    public bool TryConvert(string value, out object? result)
    {
        if (int.TryParse(value, out var intValue))
        {
            result = intValue;
            return true;
        }
        
        result = null;
        return false;
    }
}

// Registry for converters
public class TypeConverterRegistry
{
    private readonly Dictionary<string, IRouteTypeConverter> _converters = new();
    
    public TypeConverterRegistry()
    {
        // Register built-in converters
        Register(new IntTypeConverter());
        Register(new LongTypeConverter());
        Register(new DoubleTypeConverter());
        Register(new BoolTypeConverter());
        Register(new GuidTypeConverter());
        Register(new DateTimeTypeConverter());
        Register(new TimeSpanTypeConverter());
    }
    
    public void Register(IRouteTypeConverter converter)
    {
        _converters[converter.ConstraintName] = converter;
    }
    
    public IRouteTypeConverter? GetConverter(string constraintName)
    {
        return _converters.TryGetValue(constraintName, out var converter) 
            ? converter 
            : null;
    }
}
```

### Bool Converter Example (Multiple Formats)

```csharp
public class BoolTypeConverter : IRouteTypeConverter
{
    public Type TargetType => typeof(bool);
    public string ConstraintName => "bool";
    
    private static readonly HashSet<string> TrueValues = new(StringComparer.OrdinalIgnoreCase) 
    { 
        "true", "yes", "1", "on", "enabled" 
    };
    
    private static readonly HashSet<string> FalseValues = new(StringComparer.OrdinalIgnoreCase) 
    { 
        "false", "no", "0", "off", "disabled" 
    };
    
    public bool TryConvert(string value, out object? result)
    {
        if (TrueValues.Contains(value))
        {
            result = true;
            return true;
        }
        
        if (FalseValues.Contains(value))
        {
            result = false;
            return true;
        }
        
        result = null;
        return false;
    }
}
```

## Implementation Changes

### 1. Update RoutePatternParser

Current parameter parsing:
```csharp
// From: \{(\*)?([^}:]+)(:([^}]+))?\}
// Captures: {name} or {*name} or {name:constraint}
```

Already supports constraints! Just need to store them:

```csharp
// In ParsedRoute.cs
public class RouteParameter
{
    public required string Name { get; set; }
    public string? TypeConstraint { get; set; }  // Already exists!
    // ...
}
```

### 2. Update Route Matching

Route matching needs to consider type constraints:

```csharp
// In ParameterSegment.cs
public class ParameterSegment : RouteSegment
{
    public string? Constraint { get; }  // Already exists!
    
    public override bool TryMatch(string arg, out string? extractedValue)
    {
        // Current: Always matches
        extractedValue = arg;
        return true;
        
        // New: Validate constraint if present
        if (Constraint != null)
        {
            var converter = TypeConverterRegistry.GetConverter(Constraint);
            if (converter != null && !converter.TryConvert(arg, out _))
            {
                extractedValue = null;
                return false; // Doesn't match constraint
            }
        }
        
        extractedValue = arg;
        return true;
    }
}
```

### 3. Update Parameter Binding

The RouteCommandMapper needs to convert values:

```csharp
// In RouteCommandMapper.cs
private object? ConvertParameterValue(string value, Type targetType, string? constraint)
{
    // If we have a constraint, use it
    if (constraint != null)
    {
        var converter = TypeConverterRegistry.GetConverter(constraint);
        if (converter != null && converter.TryConvert(value, out var result))
        {
            return result;
        }
        throw new RouteParameterConversionException(
            $"Cannot convert '{value}' to {constraint}");
    }
    
    // No constraint - attempt conversion based on target type
    // This maintains backward compatibility
    if (targetType == typeof(string))
        return value;
        
    // Try to find converter by type
    var typeConverter = TypeConverterRegistry.GetConverterByType(targetType);
    if (typeConverter != null && typeConverter.TryConvert(value, out var converted))
    {
        return converted;
    }
    
    throw new RouteParameterConversionException(
        $"Cannot convert '{value}' to type {targetType.Name}");
}
```

## Usage Examples

### Basic Usage

```csharp
// Integer parameter
app.AddRoute("user {id:int}", (int id) => 
{
    Console.WriteLine($"Getting user {id}");
});

// Mixed types
app.AddRoute("schedule {date:datetime} {duration:timespan}", 
    (DateTime date, TimeSpan duration) => 
{
    Console.WriteLine($"Scheduled for {date} lasting {duration}");
});

// Optional constraint (relies on parameter type)
app.AddRoute("count {n}", (int n) => 
{
    // Still works - converter selected by parameter type
    Console.WriteLine($"Count: {n}");
});
```

### Error Handling

```csharp
// User input: myapp user abc
// Route: "user {id:int}"
// Result: Error: Cannot convert 'abc' to int

// User input: myapp schedule tomorrow 2hours  
// Route: "schedule {date:datetime} {duration:timespan}"
// Result: Error: Cannot convert 'tomorrow' to datetime
```

### Route Selection Based on Type

```csharp
// These are different routes!
app.AddRoute("get {id:int}", (int id) => GetById(id));
app.AddRoute("get {id:guid}", (Guid id) => GetByGuid(id));
app.AddRoute("get {name}", (string name) => GetByName(name));

// "get 123" → matches first route (int)
// "get 550e8400-e29b-41d4-a716-446655440000" → matches second route (guid)
// "get john" → matches third route (string fallback)
```

## Benefits of This Approach

1. **Type Safety at Route Level** - Routes only match if the type is correct
2. **Better Error Messages** - "Cannot convert 'abc' to int" vs runtime errors
3. **Route Disambiguation** - Same pattern with different types = different routes
4. **Clean Syntax** - `{id:int}` is intuitive and follows ASP.NET Core conventions
5. **Extensible** - Easy to add new type converters
6. **Independent** - No dependency on Cocona's type system

## Future Enhancements

### 1. Custom Converters
```csharp
app.RegisterConverter(new EmailAddressConverter());
app.AddRoute("contact {email:email}", (EmailAddress email) => ...);
```

### 2. Enum Support
```csharp
app.AddRoute("log {level:loglevel}", (LogLevel level) => ...);
// Automatically works with any enum type
```

### 3. Validation Constraints
```csharp
app.AddRoute("age {years:int:range(0,150)}", (int years) => ...);
app.AddRoute("email {addr:string:email}", (string addr) => ...);
```

### 4. Collection Types
```csharp
app.AddRoute("tags {values:int[]}", (int[] values) => ...);
// Input: "tags 1,2,3" → int[] { 1, 2, 3 }
```

## Implementation Priority

1. **Phase 1: Core Type System**
   - TypeConverterRegistry
   - Basic type converters (int, bool, double, etc.)
   - Update ParameterSegment to validate constraints

2. **Phase 2: Integration**
   - Update RouteCommandMapper for type conversion
   - Error handling and messages
   - Testing with sample app

3. **Phase 3: Advanced Types**
   - DateTime, TimeSpan, Guid
   - Enum support
   - Custom converter registration

## Conclusion

Implementing type constraints in route patterns will:
- Make TimeWarp.Cocona.Routing actually useful for real CLI apps
- Provide type safety at the route matching level
- Enable better error messages
- Set the foundation for advanced features like validation

The approach is clean, extensible, and independent of Cocona's type system, aligning with our goal of eventual complete independence.