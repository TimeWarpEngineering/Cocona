# Fork Cocona and Add Fallback Command Feature

## Overview
Cocona lacks a critical feature for building CLI wrappers: a fallback command handler to catch unmatched commands. This focused task implements just this feature to enable Luna's command router architecture.

## Problem Statement
When building Luna as a wrapper around `gwq`, we discovered that Cocona's `[PrimaryCommand]` only catches when NO command is provided, not when an unknown command is provided. We need a true fallback command handler that catches any unregistered command and routes it appropriately.

## The Fallback Command Feature
The **fallback command** is an opt-in feature:
- If you don't register a fallback handler, you don't get one (preserving current behavior)
- If you do register one, it handles all unmatched commands
- The handler receives the attempted command name and all arguments

## Implementation Details

### Files to Modify in Cocona Fork

1. **Create FallbackCommandAttribute.cs** in `src/Cocona.Core/`
```csharp
namespace Cocona;

[AttributeUsage(AttributeTargets.Method, AllowMultiple = false, Inherited = false)]
public class FallbackCommandAttribute : Attribute
{
}
```

2. **Modify CommandDescriptor.cs** in `src/Cocona.Core/Command/`
   - Add property: `public bool IsFallbackCommand { get; set; }`

3. **Modify CoconaCommandProvider.cs** (or similar command discovery class)
   - Look for methods marked with `[FallbackCommand]`
   - Store reference to fallback command descriptor

4. **Modify CoconaCommandDispatcher.cs** (or similar command execution class)
   - In the command matching logic:
     ```csharp
     // After trying to match all registered commands
     if (matchedCommand == null && _fallbackCommand != null)
     {
         // Pass the attempted command name as first argument
         var fallbackArgs = new List<string> { attemptedCommandName };
         fallbackArgs.AddRange(remainingArgs);
         
         return ExecuteCommand(_fallbackCommand, fallbackArgs);
     }
     ```

5. **Fallback Command Method Signature**
   - Must accept command name as first argument
   - Must accept remaining args array
   - Can use ICoconaCommandLineArgumentProvider for raw access

### Testing Strategy

1. **Unit Tests** in `test/Cocona.Test/`
   - Test fallback is only called when no command matches
   - Test fallback receives correct command name and args
   - Test app works normally without fallback
   - Test only one fallback command allowed

2. **Integration Test Example**
```csharp
[Test]
public async Task FallbackCommand_ReceivesUnmatchedCommands()
{
    var app = CoconaApp.Create();
    var capturedCommand = "";
    var capturedArgs = Array.Empty<string>();
    
    app.AddCommand("known", () => { });
    
    [FallbackCommand]
    void Fallback(string command, string[] args)
    {
        capturedCommand = command;
        capturedArgs = args;
    }
    
    await app.RunAsync(new[] { "unknown", "arg1", "--flag" });
    
    Assert.AreEqual("unknown", capturedCommand);
    Assert.AreEqual(new[] { "arg1", "--flag" }, capturedArgs);
}
```

### Local NuGet Deployment

1. **Version the Package**
   - Update version in `Directory.Build.props` to something like `2.10.0-fallback1`

2. **Build and Pack**
```bash
dotnet build -c Release
dotnet pack -c Release -o ~/local-nuget-feed --version-suffix fallback1
```

3. **Add Local Feed** (if not already done)
```bash
dotnet nuget add source ~/local-nuget-feed -n LocalCocona
```

4. **Update Luna's Package Reference**
```xml
<PackageReference Include="Cocona" Version="2.10.0-fallback1" />
```

### Expected Luna Usage After Implementation

```csharp
// In DefaultCommand.cs
[FallbackCommand]
[IgnoreUnknownOptions]
public static async Task HandleUnknownCommand(
    [Argument(Description = "Command to execute")] string command,
    [Argument] string[]? args = null,
    [FromService] ICoconaCommandLineArgumentProvider? commandLineProvider = null)
{
    await CommandRoutingService.RouteCommandAsync(command, args, commandLineProvider);
}
```

This will enable our elegant command router architecture to work properly!

## Success Criteria
- Luna can catch unmatched commands with `[FallbackCommand]`
- Command router can distinguish enhanced vs passthrough commands
- All existing Cocona functionality remains unchanged
- Tests pass showing opt-in behavior

## Estimated Time
4-6 hours of focused implementation and testing

## Dependencies
- Fork of https://github.com/mayuki/Cocona
- Local NuGet feed setup

## Next Steps
Once this works, implement task 019 for advanced passthrough features.