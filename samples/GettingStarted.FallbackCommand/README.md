# FallbackCommand Sample

This sample demonstrates how to use the FallbackCommand feature in Cocona to handle unmatched commands.

## Features Demonstrated

1. **Basic FallbackCommand** - Handle unknown commands with custom logic
2. **Async FallbackCommand** - Use async/await in fallback handlers
3. **Exit Code Handling** - Return custom exit codes from fallback commands
4. **Command Delegation** - Pass through to external programs

## Running the Sample

```bash
# Run a known command
dotnet run -- hello --name Alice

# Run an unknown command (triggers fallback)
dotnet run -- unknown-command --flag arg1 arg2
```

## Async Support

The main `Program.cs` demonstrates an async fallback command that:
- Accepts the attempted command name and arguments
- Simulates an async operation (checking a remote registry)
- Returns an exit code

The `AsyncExamples.cs` file shows additional async patterns:
- `Task` - Async operations without return value
- `Task<int>` - Async operations that return an exit code
- `ValueTask` - High-performance async for potentially synchronous operations
- `ValueTask<int>` - High-performance async with exit code

## Use Cases

FallbackCommand is useful for:
- Building CLI wrappers that extend existing tools
- Creating command proxies or routers
- Implementing custom "command not found" handling
- Delegating unknown commands to external programs
- Building plugin-based CLI systems