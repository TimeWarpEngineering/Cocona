# Route Organization Sample

This sample demonstrates how to organize route-based commands using static classes, providing a clean alternative to the controller pattern commonly seen in web frameworks.

## Why Static Classes Instead of Controllers?

Controllers in web frameworks are often an anti-pattern when translated to CLI applications:
- They require instantiation per request/command
- They encourage stateful designs
- They don't provide real value over simple functions
- They complicate testing and DI

Instead, this sample shows how to use static classes with static methods:
- Each command handler is a pure function
- No unnecessary object instantiation
- Full dependency injection support
- Clear organization by feature area
- Easy to test individual handlers

## Project Structure

```
GettingStarted.RouteOrganization/
├── Commands/
│   ├── GitCommands.cs      # Git-related command handlers
│   ├── UserCommands.cs     # User management commands
│   ├── DataCommands.cs     # Data processing commands
│   └── ConfigCommands.cs   # Configuration commands
├── Services/
│   ├── IConfigurationService.cs
│   └── ConfigurationService.cs
└── Program.cs              # Route registration
```

## Key Benefits

1. **Organization**: Commands are grouped logically without the overhead of controller classes
2. **Independence**: Each handler is self-contained and can be tested in isolation
3. **DI Support**: Services are injected directly into static method parameters
4. **Simplicity**: No base classes, no inheritance, no framework magic
5. **Discoverability**: Easy to find all git commands in `GitCommands.cs`

## Example Usage

```bash
# Git commands
dotnet run -- git status
dotnet run -- git commit --message "Initial commit"
dotnet run -- git branch feature-xyz

# User commands
dotnet run -- user get 1
dotnet run -- user list --active-only true
dotnet run -- user create "John Doe" "john@example.com"

# Data commands
dotnet run -- data import sales.csv --format csv
dotnet run -- data export report.json --format json --compress true

# Config commands (with DI)
dotnet run -- config get api.url
dotnet run -- config set api.timeout 60
dotnet run -- config list
```

## Static Handler Pattern

```csharp
public static class GitCommands
{
    // Simple handler
    public static void Status(ILogger<Program> logger)
    {
        logger.LogInformation("Checking git status...");
        // Implementation
    }
    
    // Handler with parameters and DI
    public static void Commit(string message, IRepository repo, ILogger<Program> logger)
    {
        logger.LogInformation("Creating commit: {Message}", message);
        repo.Commit(message);
    }
}
```

## Registration Pattern

```csharp
// In Program.cs
app.AddRoute("git status", GitCommands.Status, "Show the working tree status");
app.AddRoute("git commit --message {message}", GitCommands.Commit, "Commit changes");
```

This approach gives you all the organizational benefits of grouping related commands without the unnecessary complexity of controller classes.