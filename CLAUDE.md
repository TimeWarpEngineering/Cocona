# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

Cocona is a micro-framework for building console applications on .NET, similar to ASP.NET Core for web applications. It provides a minimal API style with powerful features like dependency injection, command parsing, and sub-commands.

## Essential Commands

### Build and Test
```bash
# Build the entire solution
dotnet build -c Release

# Run all tests
dotnet test -c Release

# Run specific test project
dotnet test test/Cocona.Test/Cocona.Test.csproj

# Create NuGet packages
dotnet pack -c Release

# Run a specific sample
cd samples/GettingStarted.MinimalApp
dotnet run -- --name "World"
```

### Development Workflow
```bash
# Restore dependencies
dotnet restore

# Build in Debug mode for development
dotnet build

# Run tests with detailed output
dotnet test --logger "console;verbosity=detailed"

# Run specific test by name
dotnet test --filter "FullyQualifiedName~CommandTest"
```

### Publishing to Local NuGet Feed
```bash
# Quick publish all packages to local feed
cd /home/steventcramer/worktrees/github.com/TimeWarpEngineering/Cocona/default-command
dotnet pack ./src/Cocona.Core/Cocona.Core.csproj -c Release -o ~/local-nuget-feed/
dotnet pack ./src/Cocona/Cocona.csproj -c Release -o ~/local-nuget-feed/
dotnet pack ./src/Cocona.Lite/Cocona.Lite.csproj -c Release -o ~/local-nuget-feed/

# Version is controlled in src/Directory.Build.props (VersionPrefix and VersionSuffix)
# See docs/developer/publish-local-nuget.md for detailed instructions
```

## Architecture Overview

### Project Structure
- **Cocona.Core**: Core functionality without Microsoft.Extensions dependencies
- **Cocona**: Full framework with DI, hosting, and configuration support
- **Cocona.Lite**: Lightweight version for simple scenarios

### Key Components

1. **Command System** (src/Cocona.Core/Command/)
   - `CoconaCommandProvider`: Discovers and provides commands from types
   - `CommandDescriptor`: Describes command metadata
   - `CommandDispatcher`: Executes commands with parameter binding

2. **Parameter Binding** (src/Cocona.Core/CommandLine/)
   - `CoconaCommandLineParser`: Parses command-line arguments using getopt semantics
   - `CoconaParameterBinder`: Binds parsed values to method parameters
   - Supports options, arguments, and services from DI

3. **Help System** (src/Cocona.Core/Help/)
   - `CoconaHelpRenderer`: Generates help text
   - `HelpMessage`: Structured help representation
   - Automatic help generation with `--help` flag

4. **Application Hosting**
   - `CoconaApp`: Entry point for minimal API style
   - `CoconaAppHostBuilder`: Configures the application
   - Integration with `Microsoft.Extensions.Hosting` for full apps

### Command Registration Flow
1. Commands are discovered from methods (minimal API) or class methods
2. `CommandDescriptor` created with metadata from attributes and conventions
3. Commands registered in `CommandCollection`
4. `CommandDispatcher` matches input and executes appropriate command

### Parameter Binding Pipeline
1. `CoconaCommandLineParser` parses raw arguments
2. `ParsedCommandLine` contains options and arguments
3. `CoconaParameterBinder` converts values to parameter types
4. Services injected from DI container
5. Command method invoked with bound parameters

## Important Patterns

### Testing Approach
- Unit tests use xUnit with extensive use of theory data
- Tests focus on parser behavior, parameter binding, and command execution
- Mock implementations in `Microsoft.Extensions.DependencyInjection.FakeDI` for lightweight testing

### Error Handling
- `CommandNotFoundException`: No matching command
- `ParameterBinderException`: Parameter binding failures
- `CoconaException`: Base exception type
- User-friendly error messages with suggestions

### Localization
- `ICoconaLocalizer` abstraction for message localization
- Default implementation uses .NET resources
- All user-facing strings go through localizer

## Development Tips

- When adding new features, consider both Cocona and Cocona.Lite packages
- Maintain compatibility with .NET Standard 2.0 for Cocona.Core
- Follow existing patterns for command discovery and parameter binding
- Add corresponding samples to demonstrate new features
- Ensure help generation works correctly for new option types

### FallbackCommand with Help Override
- FallbackCommand can intercept `--help` with `OverrideBuiltInHelp = true`
- Help override is checked early in `CoconaCommandResolver.ParseAndResolve`
- Works with both minimal API (`AddFallbackCommand(delegate, overrideBuiltInHelp: true)`) and class-based (`[FallbackCommand(OverrideBuiltInHelp = true)]`)
- Enables unified help for CLI wrappers that need to show both their features and underlying tool options
- See Luna example for complete implementation