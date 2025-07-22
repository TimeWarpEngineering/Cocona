# TimeWarp.Cocona.Routing - Help System Documentation

## Overview

In TimeWarp.Cocona.Routing, help is implemented as **just another route**. There's no special help interception or complex help system - help is simply a command like any other.

## Key Concept: Help is Just a Route

```csharp
// Help is added exactly like any other route
app.AddRoute("--help", ShowHelp, "Show help for all commands");
```

This approach means:
- ✅ No special handling required
- ✅ Help works exactly like other commands
- ✅ You can have multiple levels of help
- ✅ Specificity rules apply (more specific routes match first)

## Basic Help Implementation

### 1. Simple Help for All Routes

```csharp
// Add a general help route that shows all available commands
app.AddRoute("--help", () => 
{
    var endpointBuilder = app.Services.GetRequiredService<IEndpointCollectionBuilder>();
    var helpProvider = new RouteHelpProvider(endpointBuilder.EndpointCollection);
    helpProvider.ShowHelp();
}, "Show help for all commands");
```

### 2. Using the -h Alias

```csharp
// Support both --help and -h
app.AddRoute("--help", ShowHelp, "Show help");
app.AddRoute("-h", ShowHelp, "Show help");
```

## Hierarchical Help

You can create specific help for different command groups:

```csharp
// General help
app.AddRoute("--help", ShowAllHelp, "Show all commands");

// Git-specific help
app.AddRoute("git --help", ShowGitHelp, "Show git commands");

// Command-specific help
app.AddRoute("git status --help", ShowGitStatusHelp, "Show git status help");
app.AddRoute("git commit --help", ShowGitCommitHelp, "Show git commit help");
```

## Help Priority (Specificity)

More specific routes match first:

1. `myapp git status --help` → Matches "git status --help" route
2. `myapp git --help` → Matches "git --help" route  
3. `myapp --help` → Matches "--help" route

## Implementation Examples

### Example 1: Simple Help

```csharp
app.AddRoute("--help", () => 
{
    Console.WriteLine("Available commands:");
    Console.WriteLine("  status      - Show status");
    Console.WriteLine("  version     - Show version");
    Console.WriteLine("  git status  - Show git status");
}, "Show help");
```

### Example 2: Using RouteHelpProvider

```csharp
app.AddRoute("--help", () => 
{
    // RouteHelpProvider automatically formats all registered routes
    var endpoints = app.Services.GetRequiredService<IEndpointCollectionBuilder>()
                       .EndpointCollection;
    var helpProvider = new RouteHelpProvider(endpoints);
    helpProvider.ShowHelp();
}, "Show all available routes");
```

### Example 3: Context-Sensitive Help

```csharp
// Different help based on context
app.AddRoute("--help", ShowGeneralHelp);
app.AddRoute("docker --help", ShowDockerHelp);
app.AddRoute("docker run --help", ShowDockerRunHelp);
app.AddRoute("npm --help", ShowNpmHelp);
app.AddRoute("npm install --help", ShowNpmInstallHelp);
```

## Best Practices

### 1. Always Include a General Help Route
```csharp
app.AddRoute("--help", ShowAllCommands, "Show all available commands");
```

### 2. Add Descriptions to All Routes
```csharp
// Good - includes description
app.AddRoute("git status", GitStatus, "Show the working tree status");

// Less helpful - no description
app.AddRoute("git status", GitStatus);
```

### 3. Consider Help Anywhere
Since routes can have `--help` anywhere, these all work:
- `myapp --help`
- `myapp git --help`
- `myapp git status --help`
- `myapp git commit --message "test" --help`

The help route will match whenever `--help` appears in the arguments.

### 4. Group Related Help
```csharp
// Create a helper method for consistent help
void AddCommandWithHelp(string command, Action handler, string description)
{
    app.AddRoute(command, handler, description);
    app.AddRoute($"{command} --help", () => 
    {
        Console.WriteLine($"{command} - {description}");
    }, $"Show help for {command}");
}

// Use it for all commands
AddCommandWithHelp("git status", GitStatus, "Show working tree status");
AddCommandWithHelp("git commit", GitCommit, "Record changes to repository");
```

## Complete Example

```csharp
var builder = CoconaApp.CreateBuilder(args);
builder.Services.AddCoconaRouting();
var app = builder.Build();

// Regular commands
app.AddRoute("status", ShowStatus, "Show application status");
app.AddRoute("git status", GitStatus, "Show working tree status");
app.AddRoute("git commit --message {msg}", GitCommit, "Commit with message");

// Help routes - just like any other route!
app.AddRoute("--help", () => 
{
    var endpoints = app.Services.GetRequiredService<IEndpointCollectionBuilder>()
                       .EndpointCollection;
    new RouteHelpProvider(endpoints).ShowHelp();
}, "Show all commands");

app.AddRoute("git --help", () => 
{
    Console.WriteLine("Git commands:");
    Console.WriteLine("  git status              - Show working tree status");
    Console.WriteLine("  git commit --message    - Commit with message");
}, "Show git commands");

app.Run();
```

## Summary

The beauty of TimeWarp.Cocona.Routing's help system is its simplicity:
- **No special help framework** - Help is just a route
- **No complex configuration** - Add help like any command
- **Fully flexible** - Create any help structure you want
- **Consistent behavior** - Help follows the same rules as all routes

This approach makes help predictable, easy to implement, and completely customizable to your application's needs.