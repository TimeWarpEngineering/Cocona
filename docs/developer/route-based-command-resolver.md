# Route-Based Command Resolver Design

## Overview

This document outlines a new approach to command resolution in Cocona that uses route patterns similar to ASP.NET Core's routing system. Instead of hierarchical sub-commands with recursive resolution, commands are matched using flat route patterns that include both command segments and options.

## Motivation

The current command resolution system in Cocona uses a hierarchical structure with sub-commands and recursive resolution. While functional, this approach:

- Adds complexity with recursive resolution logic
- Makes it harder to understand which command will be matched
- Differs from the familiar ASP.NET Core routing model
- Makes it challenging to enhance existing CLI tools with specific option combinations

The route-based approach treats the command line as just another transport layer for an API, using the same routing patterns that web developers already understand.

## Core Concepts

### Route Patterns

A route pattern consists of:
- **Command segments**: The command and sub-command names (e.g., `git commit`)
- **Options**: Command-line options that are part of the route match (e.g., `--amend`)
- **Parameters**: Values extracted from the command line (e.g., `{message}`)
- **Pass-through**: Catch-all patterns for remaining arguments (e.g., `{*passthrough}`)

### Examples

```csharp
// Basic command
app.AddCommand("git status", GitStatusHandler);

// Command with required option
app.AddCommand("git commit --amend", GitCommitAmendHandler);

// Command with option parameter
app.AddCommand("git commit --message {msg}", GitCommitWithMessage);

// Sub-command with pass-through
app.AddCommand("docker run {*passthrough}", DockerRunPassthrough);

// Top-level catch-all
app.AddCommand("git {*passthrough}", GitPassthrough);
```

## Route Matching Rules

### 1. Specificity Order

Routes are matched from most specific to least specific:

```csharp
// Order of matching for "git commit --amend --no-edit"
1. "git commit --amend --no-edit"    // Exact match
2. "git commit --amend"               // Partial match
3. "git commit"                       // Base command
4. "git {*passthrough}"               // Catch-all
```

### 2. Option Normalization

Options should be normalized before matching to handle:

- **Order independence**: `--amend -m "test"` matches same as `-m "test" --amend`
- **Alias expansion**: `-m` expanded to `--message`
- **Consistent formatting**: Options sorted alphabetically

### 3. Multi-Level Pass-Through

Sub-commands can have their own pass-through patterns:

```csharp
// Enhanced docker run with specific options
app.AddCommand("docker run --enhance-logs", DockerRunEnhanced);

// Pass-through for other docker run variations
app.AddCommand("docker run {*passthrough}", DockerRunPassthrough);

// Pass-through for other docker commands
app.AddCommand("docker {*passthrough}", DockerPassthrough);
```

## Pattern Syntax

### Basic Patterns

| Pattern | Description | Example Match |
|---------|-------------|---------------|
| `git status` | Exact command match | `git status` |
| `git commit --amend` | Command with required option | `git commit --amend` |
| `git log --max-count {n}` | Option with parameter | `git log --max-count 10` |
| `kubectl get {resource}` | Positional parameter | `kubectl get pods` |
| `npm {*args}` | Catch-all pass-through | `npm install express` |

### Advanced Patterns

| Pattern | Description | Example Match |
|---------|-------------|---------------|
| `git commit [--amend]` | Optional option | `git commit` or `git commit --amend` |
| `npm install [--save\|--save-dev]` | Option group (OR) | `npm install --save` |
| `git push !--force` | Negative match (NOT) | `git push` but not `git push --force` |
| `git log --max-count {n:int:range(1,100)}` | Constrained parameter | `git log --max-count 50` |

## Enhancement Scenarios

The route-based approach excels at enhancing existing CLI tools:

```csharp
// Enhance specific git operations
app.AddCommand("git commit --enhance", MyGitCommit);    // Your enhancement
app.AddCommand("git commit {*args}", GitCommitPassthrough); // Original git commit
app.AddCommand("git {*args}", GitPassthrough);          // Other git commands

// Enhance docker with logging
app.AddCommand("docker run --enhance-logs {image}", DockerRunWithLogs);
app.AddCommand("docker run {*args}", DockerRunPassthrough);
app.AddCommand("docker {*args}", DockerPassthrough);
```

## API Design Options

### Minimal API Style

#### Option 1: AddRoute Method
```csharp
app.AddRoute("git commit --amend", () => Console.WriteLine("Amending commit"));
app.AddRoute("git {*passthrough}", (string[] args) => Console.WriteLine($"Git: {string.Join(" ", args)}"));
```

#### Option 2: MapCommand (ASP.NET Core Style)
```csharp
app.MapCommand("docker run --enhance-logs {image}", (string image) => { });
app.MapCommand("docker {*passthrough}", (string[] args) => { });
```

#### Option 3: Route Builder Pattern
```csharp
app.MapCommandRoute("kubectl get pods")
   .WithOption("--watch")
   .WithOption("--enhanced")
   .To(() => Console.WriteLine("Enhanced kubectl"));
```

#### Option 4: Wrap Existing Tools
```csharp
app.WrapCliTool("docker")
   .Enhance("run --enhance-logs {image}", (string image) => { })
   .PassthroughEverythingElse();
```

### Class-Based Style

#### Option 1: Route Attribute
```csharp
public class GitCommands
{
    [Route("git status")]
    public void Status() { }
    
    [Route("git commit --message {message}")]
    [Route("git commit -m {message}")] // Multiple routes
    public void CommitWithMessage(string message) { }
}
```

#### Option 2: Generic Base Class
```csharp
public class DockerRunEnhanced : RouteCommand<DockerRunOptions>
{
    public override string Route => "docker run --enhance-logs {image}";
    public override void Execute(DockerRunOptions options) { }
}
```

#### Option 3: Convention-Based
```csharp
[RoutePrefix("npm")]
public class NpmCommands
{
    public void Install(string package) { } // → "npm install {package}"
    public void Install_SaveDev(string package) { } // → "npm install {package} --save-dev"
}
```

## Implementation Strategy

### 1. RouteBasedCommandResolver

Implement `ICoconaCommandResolver` with route-based matching:

```csharp
public class RouteBasedCommandResolver : ICoconaCommandResolver
{
    public CommandResolverResult ParseAndResolve(
        CommandCollection commandCollection, 
        IReadOnlyList<string> args)
    {
        // 1. Parse args into segments and options
        // 2. Normalize options (expand aliases, sort)
        // 3. Try each route pattern in specificity order
        // 4. Return first match or unsuccessful result
    }
}
```

### 2. Route Registration

Extend command descriptors to include route patterns:

```csharp
public class CommandDescriptor
{
    // Existing properties...
    
    // New route-based properties
    public string? RoutePattern { get; set; }
    public int RouteOrder { get; set; } // For precedence
}
```

### 3. Integration

#### Current Registration

The `ICoconaCommandResolver` is registered in `src/Cocona/Hosting/CoconaServiceCollectionExtensions.cs`:

```csharp
services.TryAddTransient<ICoconaCommandResolver, CoconaCommandResolver>();
```

Using `TryAddTransient` means it only registers if not already registered, allowing users to override.

#### How to Enable Route-Based Resolver

**Option 1: Manual Registration (Available Today)**
```csharp
var builder = CoconaApp.CreateBuilder(args);

// Register custom resolver BEFORE framework services
builder.Services.AddTransient<ICoconaCommandResolver, RouteBasedCommandResolver>();

var app = builder.Build();
```

**Option 2: Configuration API (Proposed)**
```csharp
var builder = CoconaApp.CreateBuilder(args);

// Configure Cocona to use route-based resolver
builder.UseCocona(options =>
{
    options.UseRouteBasedResolver = true;
});

var app = builder.Build();
```

**Option 3: Extension Method (Proposed)**
```csharp
var builder = CoconaApp.CreateBuilder(args);

// Extension method for route-based commands
builder.UseRouteBasedCommands();

var app = builder.Build();
```

**Option 4: Separate Package (Proposed)**
```csharp
// Install-Package Cocona.RouteBasedCommands

var builder = CoconaApp.CreateBuilder(args);

// Adds all route-based services
builder.AddRouteBasedCommands();

var app = builder.Build();
```

## Benefits

1. **Familiar Model**: Uses the same mental model as ASP.NET Core routing
2. **Flat Structure**: No complex hierarchies or recursive resolution
3. **Predictable**: Clear precedence rules for route matching
4. **Powerful**: Supports complex enhancement scenarios with pass-through
5. **Debuggable**: Can list all routes and trace matching logic

## Migration Strategy

### The Challenge

Currently, Cocona uses a single `ICoconaCommandResolver` instance with no built-in fallback mechanism. This makes it an all-or-nothing choice between the hierarchical resolver and route-based resolver.

### Solution: Composite Resolver Pattern

Create a composite resolver that tries multiple resolvers in order:

```csharp
public class CompositeCommandResolver : ICoconaCommandResolver
{
    private readonly IEnumerable<ICoconaCommandResolver> _resolvers;
    
    public CompositeCommandResolver(IEnumerable<ICoconaCommandResolver> resolvers)
    {
        _resolvers = resolvers;
    }
    
    public CommandResolverResult ParseAndResolve(
        CommandCollection commandCollection, 
        IReadOnlyList<string> args)
    {
        foreach (var resolver in _resolvers)
        {
            var result = resolver.ParseAndResolve(commandCollection, args);
            if (result.Success)
            {
                return result;
            }
        }
        
        // Return unsuccessful result from last resolver
        return _resolvers.Last().ParseAndResolve(commandCollection, args);
    }
}
```

### Gradual Migration Options

#### Option 1: Attribute-Based Migration
Mark specific commands to use route-based resolution:

```csharp
// Old hierarchical command (still works)
app.AddCommand("status", () => { });

// New route-based command
[RouteBasedCommand]
app.AddRoute("git commit --amend", () => { });

// Or class-based
[RouteBasedCommand]
public class GitCommands
{
    [Route("git status")]
    public void Status() { }
}
```

#### Option 2: Separate Registration Methods
Use different methods for different resolution strategies:

```csharp
var builder = CoconaApp.CreateBuilder(args);

// Enable hybrid mode
builder.UseHybridResolver();

var app = builder.Build();

// Traditional hierarchical commands
app.AddCommand("oldstyle", () => { });

// Route-based commands
app.AddRoute("git commit --amend", () => { });
app.MapCommand("docker run {*args}", (string[] args) => { });
```

#### Option 3: Command Collection Segregation
Separate command collections for each resolver:

```csharp
public class HybridCommandResolver : ICoconaCommandResolver
{
    private readonly RouteBasedCommandResolver _routeBased;
    private readonly CoconaCommandResolver _hierarchical;
    
    public CommandResolverResult ParseAndResolve(
        CommandCollection commandCollection, 
        IReadOnlyList<string> args)
    {
        // Try route-based commands first
        var routeCommands = commandCollection.Where(c => c.RoutePattern != null);
        var routeResult = _routeBased.ParseAndResolve(routeCommands, args);
        if (routeResult.Success) return routeResult;
        
        // Fall back to hierarchical
        var hierarchicalCommands = commandCollection.Where(c => c.RoutePattern == null);
        return _hierarchical.ParseAndResolve(hierarchicalCommands, args);
    }
}
```

#### Option 4: Progressive Enhancement
Start with pass-through patterns for gradual adoption:

```csharp
// Phase 1: Add enhancement for specific scenarios
app.AddRoute("git commit --verbose --enhanced", MyGitCommit);
app.AddCommand("git", GitPassthrough); // Everything else

// Phase 2: Add more specific routes
app.AddRoute("git commit --amend", GitAmend);
app.AddRoute("git status --porcelain", GitStatusPorcelain);

// Phase 3: Eventually remove hierarchical commands
```

### Registration for Hybrid Mode

```csharp
public static class HybridModeExtensions
{
    public static ICoconaAppBuilder UseHybridResolver(this ICoconaAppBuilder builder)
    {
        builder.Services.AddTransient<RouteBasedCommandResolver>();
        builder.Services.AddTransient<CoconaCommandResolver>();
        builder.Services.AddTransient<ICoconaCommandResolver, CompositeCommandResolver>();
        
        return builder;
    }
}
```

### Benefits of Gradual Migration

1. **No Breaking Changes**: Existing commands continue to work
2. **Incremental Adoption**: Migrate one command at a time
3. **A/B Testing**: Run both styles side-by-side
4. **Rollback Safety**: Easy to revert individual commands
5. **Learning Curve**: Teams can adopt gradually

## Challenges and Solutions

### Challenge 1: Option Order Independence

**Problem**: `git commit -m "test" --amend` should match the same route as `git commit --amend -m "test"`

**Solution**: Normalize options before matching by sorting them alphabetically and expanding aliases.

### Challenge 2: Complex Option Combinations

**Problem**: Some commands may need to match based on multiple option conditions.

**Solution**: Support pattern syntax for AND (`--opt1 --opt2`), OR (`[--opt1|--opt2]`), and NOT (`!--opt`) operations.

### Challenge 3: Backwards Compatibility

**Problem**: Existing Cocona applications use hierarchical sub-commands.

**Solution**: 
- Keep the existing `CoconaCommandResolver` as default
- Allow opt-in to route-based resolver via configuration
- Provide migration tools to convert hierarchical commands to route patterns

## Future Enhancements

1. **Route Debugging**: Add route inspection APIs to list all routes and test matches
2. **Route Constraints**: Support custom constraints like `{id:guid}` or `{count:positive}`
3. **Route Templates**: Allow reusable route pattern templates
4. **Performance**: Compile route patterns for faster matching
5. **Integration**: Support attribute-based routing like `[Route("git commit --amend")]`

## Conclusion

The route-based command resolver brings the familiarity and power of ASP.NET Core routing to CLI applications. It simplifies command matching while enabling sophisticated enhancement scenarios, making Cocona truly feel like "ASP.NET Core for CLI applications."