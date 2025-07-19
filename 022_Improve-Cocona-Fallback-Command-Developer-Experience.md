# Improve Cocona Fallback Command Developer Experience

## Overview
After implementing the FallbackCommand feature in Cocona, several improvements would significantly enhance the developer experience and make the feature more intuitive to use.

## Current Pain Points
1. ~~Fallback commands must be synchronous (return `int`), forcing awkward async workarounds~~ ✅ COMPLETED
2. Static methods aren't supported, causing unnecessary code analysis warnings
3. Error message "Command not yet implemented" is confusing for end users
4. ~~Documentation doesn't clearly explain the required method signature~~ ✅ COMPLETED (Added to README and XML docs)
5. ~~Registration intent isn't clear from the API~~ ✅ COMPLETED (Added `AddFallbackCommand` extension method)

## Proposed Improvements

### 1. ✅ COMPLETED: Support Async Fallback Commands
Async support has been implemented and tested. Fallback commands now support:
- `Task` - Async operations without return value
- `Task<int>` - Async operations that return an exit code
- `ValueTask` - High-performance async without return value
- `ValueTask<int>` - High-performance async with exit code

```csharp
// Now supported - natural async/await
[FallbackCommand]
public async Task<int> HandleUnknownCommand(string command, string[]? args)
{
    await DoAsyncWork();
    return 0;
}

// Also supported with AddFallbackCommand
app.AddFallbackCommand(async ([Argument] string command, [Argument] string[]? args) =>
{
    await ProcessCommandAsync(command, args);
    return 0;
});
```

See: `samples/GettingStarted.FallbackCommand/` for examples.

### 2. Allow Static Methods
Support static methods to avoid CA1822 warnings:

```csharp
[FallbackCommand]
public static async Task<int> HandleUnknownCommand(string command, string[]? args)
{
    // No need for pragma warning disable
}
```

### 3. Improve Error Messages
Replace "Command not yet implemented" with clearer messages:
- "Unknown command: 'list'"
- "Command 'list' not found. Run 'app --help' for available commands."
- Or make it configurable via options

### 4. Enhance Documentation
Add clear documentation showing:
- FallbackCommand is opt-in (no fallback if not registered)
- Exact method signatures supported
- Difference between [FallbackCommand] and [PrimaryCommand]
- Common use case: building CLI wrappers

### 5. ✅ COMPLETED: Add Registration Helper
`AddFallbackCommand` extension method has been implemented:

```csharp
// Old way - not obvious this registers a fallback
app.AddCommand("fallback", ([Argument] string command, [Argument] string[]? args) => { })
    .WithMetadata(new FallbackCommandAttribute());

// New way - clear intent
app.AddFallbackCommand(([Argument] string command, [Argument] string[]? args) => 
{
    // Handle unknown command
});
```

### 6. Support Multiple Fallback Handlers (Future)
Enable routing patterns for complex scenarios:

```csharp
[FallbackCommand(Pattern = "repo *")]
public async Task HandleRepoCommands(string subcommand, string[]? args)
{
    // Route repo commands to ghq
}

[FallbackCommand] // Default fallback
public async Task HandleOtherCommands(string command, string[]? args)
{
    // Route other commands to gwq
}
```

## Implementation Priority
1. ~~Async support (most important - affects all users)~~ ✅ COMPLETED
2. Static method support (quality of life) - NEXT PRIORITY
3. Better error messages (improves user experience)
4. ~~Documentation (helps adoption)~~ ✅ COMPLETED
5. ~~Registration helper (API clarity)~~ ✅ COMPLETED
6. Multiple handlers (advanced feature)

## Benefits
- More natural async/await patterns
- Cleaner code without warning suppressions
- Better user experience with clear error messages
- Easier adoption with good documentation
- More powerful routing capabilities

## Static Method Support - Analysis

### Current Limitation
Cocona currently doesn't support static methods for commands, requiring instance methods only. This causes CA1822 warnings ("Member does not access instance data and can be marked as static").

### Required Changes
To support static fallback methods, we would need to modify:

1. **CoconaCommandProvider.cs** - Update `GetCommandMethodFromDelegate` and `GetCommandMethodsFromType` to:
   - Accept static methods (currently filters by `!method.IsStatic`)
   - Handle both static and instance methods appropriately

2. **CoconaCommandInvoker.cs** - Update invocation logic to:
   - Check if method is static
   - Pass `null` for instance parameter when invoking static methods
   - Current code: `method.Invoke(commandInstance, invokeArgs)`
   - Static support: `method.Invoke(method.IsStatic ? null : commandInstance, invokeArgs)`

3. **DI Container Integration** - Ensure static methods work with:
   - Parameter injection (should work as-is for method parameters)
   - No instance creation needed for static methods

### Estimated Effort
- Low complexity: ~2-3 hours
- Main work is removing static method restrictions and testing
- Risk: May need to verify all command discovery paths support static methods

### Example After Implementation
```csharp
[FallbackCommand]
public static async Task<int> HandleUnknownCommand(
    [Argument] string command, 
    [Argument] string[]? args,
    ILogger<Program> logger) // DI still works for parameters
{
    logger.LogWarning("Unknown command: {Command}", command);
    return 1;
}
```

## References
- Original fallback implementation: Task 019
- Usage example: Luna's DefaultCommand.cs
- Completed enhancements: Async support, AddFallbackCommand method, Documentation