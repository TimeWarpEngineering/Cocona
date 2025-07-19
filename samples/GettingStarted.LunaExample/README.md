# Luna Example - Sub-Command Fallback

This example demonstrates how to use sub-command fallback to enhance specific commands while passing through others to an underlying tool.

## Use Case

Luna is a fictional CLI tool that wraps GHQ (GitHub Query) to add enhanced functionality to specific commands while transparently passing through all other commands to GHQ.

## Key Features

- **Enhanced `luna repo clone`**: Adds pre-commit hooks and dependency installation before calling GHQ
- **Pass-through for other repo commands**: All other `luna repo` sub-commands transparently call GHQ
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
    
    // Fallback for all other sub-commands
    x.AddFallbackCommand(([Argument] string command, [Argument] string[]? args) =>
    {
        // Pass through to underlying tool
    })
    .WithMetadata(new HiddenAttribute()); // Hide from help
});
```

This pattern allows you to gradually enhance specific commands in a CLI wrapper while maintaining compatibility with the underlying tool.