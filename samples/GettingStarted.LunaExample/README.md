# Luna Example - Sub-Command Fallback with Help Override

This example demonstrates how to use sub-command fallback with help override to create CLI wrappers that enhance specific commands while passing through others to an underlying tool.

## Use Case

Luna is a fictional CLI tool that wraps GHQ (GitHub Query) to add enhanced functionality to specific commands while transparently passing through all other commands to GHQ.

## Key Features

- **Enhanced `luna repo clone`**: Adds pre-commit hooks and dependency installation before calling GHQ
- **Pass-through for other repo commands**: All other `luna repo` sub-commands transparently call GHQ
- **Unified help experience**: `--help` shows both Luna enhancements and GHQ commands in one place
- **Additional Luna commands**: Has its own `status` and `config` commands

## Running the Example

```bash
# Enhanced clone command (intercepted by Luna)
dotnet run -- repo clone https://github.com/user/repo
# Output:
# 🌙 Luna Enhanced Clone: https://github.com/user/repo
# 🚀 Setting up pre-commit hooks...
# 📦 Installing dependencies...
# [Simulating GHQ execution: ghq get https://github.com/user/repo]
# ✨ Luna enhancements complete!

# Other repo commands pass through to GHQ
dotnet run -- repo list
# Output:
# 🔄 Passing through to GHQ: repo list
# [GHQ list output]

# Luna's own commands
dotnet run -- status
# Output:
# Luna status: OK

# Unified help (shows both Luna and GHQ commands)
dotnet run -- repo --help
# Output:
# 🌙 Luna Repo Commands (Enhanced)
#
# Luna-enhanced commands:
#   clone <repository>    Enhanced clone with pre-commit hooks and dependencies
#
# GHQ passthrough commands:
#   list                  List local repositories
#   root                  Show repositories root
#   create <repo>         Create a new repository
#   get <repository>      Clone repository (use 'luna repo clone' for enhanced version)
#
# All other GHQ commands are passed through directly.
# For full GHQ help, run: ghq --help
```

## Implementation Pattern

```csharp
app.AddSubCommand("repo", x =>
{
    // Enhanced command
    x.AddCommand("clone", ([Argument] string repository) =>
    {
        // Luna-specific enhancements
        // Then call underlying tool
    });
    
    // Fallback for all other sub-commands with help override
    x.AddFallbackCommand(([Argument] string command, [Argument] string[]? args) =>
    {
        if (command == "help")
        {
            // Show unified help including both Luna and GHQ commands
            ShowUnifiedHelp();
            return 0;
        }
        
        // Pass through to underlying tool
        return ExecuteGhq(command, args);
    }, overrideBuiltInHelp: true);  // Enable help override
});
```

This pattern allows you to gradually enhance specific commands in a CLI wrapper while maintaining compatibility with the underlying tool.

## Class-Based Example

See `LunaClassBased.cs` for the same functionality using class-based commands with the `[FallbackCommand(OverrideBuiltInHelp = true)]` attribute.