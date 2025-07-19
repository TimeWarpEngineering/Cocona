# Improve Cocona Fallback Command Developer Experience

## Overview
After implementing the FallbackCommand feature in Cocona, several improvements would significantly enhance the developer experience and make the feature more intuitive to use.

## Current Pain Points
1. Fallback commands must be synchronous (return `int`), forcing awkward async workarounds
2. Static methods aren't supported, causing unnecessary code analysis warnings
3. Error message "Command not yet implemented" is confusing for end users
4. Documentation doesn't clearly explain the required method signature
5. Registration intent isn't clear from the API

## Proposed Improvements

### 1. Support Async Fallback Commands (HIGHEST PRIORITY)
Allow fallback commands to be async, matching modern .NET patterns:

```csharp
// Current - forced to use blocking wait
[FallbackCommand]
public int HandleUnknownCommand(string command, string[]? args)
{
    Task.Run(async () => await DoAsyncWork()).Wait();
    return 0;
}

// Proposed - natural async/await
[FallbackCommand]
public async Task<int> HandleUnknownCommand(string command, string[]? args)
{
    await DoAsyncWork();
    return 0;
}
```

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

### 5. Add Registration Helper
Make fallback intent explicit:

```csharp
// Current - not obvious this registers a fallback
app.AddCommands<DefaultCommand>();

// Proposed - clear intent
app.AddFallbackCommand<DefaultCommand>();
// or
app.AddCommands<DefaultCommand>().AsFallback();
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
1. Async support (most important - affects all users)
2. Static method support (quality of life)
3. Better error messages (improves user experience)
4. Documentation (helps adoption)
5. Registration helper (API clarity)
6. Multiple handlers (advanced feature)

## Benefits
- More natural async/await patterns
- Cleaner code without warning suppressions
- Better user experience with clear error messages
- Easier adoption with good documentation
- More powerful routing capabilities

## References
- Original fallback implementation: Task 019
- Usage example: Luna's DefaultCommand.cs