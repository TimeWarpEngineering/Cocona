# Route-Based Command Resolver - Implementation Summary

## Overview

We have successfully implemented a complete route-based command resolver for Cocona that brings ASP.NET Core-style routing to CLI applications. This allows for powerful command matching patterns and enables enhancement scenarios for existing CLI tools.

## Key Features Implemented

### 1. Core Route Matching
- ✅ Literal segment matching (`git commit`)
- ✅ Parameter extraction (`{name}`, `{*args}`)
- ✅ Option matching (`--amend`, `-m`)
- ✅ Option value extraction (`--message {msg}`)
- ✅ Catch-all patterns (`{*args}`)

### 2. Advanced Features
- ✅ **Option Order Independence**: `--amend -m "test"` matches same as `-m "test" --amend`
- ✅ **Option Aliases**: Explicit syntax `--message|-m` for defining aliases
- ✅ **Multi-Level Pass-through**: Specificity-based matching ensures proper fallback
- ✅ **Specificity Scoring**: More specific routes match before general ones

### 3. Integration
- ✅ Composite resolver pattern for gradual migration
- ✅ Works alongside traditional Cocona commands
- ✅ Simple API: `app.AddRoute(pattern, handler)`

## Architecture

### Core Components

1. **RouteBasedCommandResolver** (`src/Cocona.Core/Command/RouteBasedResolver/`)
   - Main resolver implementing `ICoconaCommandResolver`
   - Handles route matching and command resolution

2. **Route Segments** (`src/Cocona.Core/Routing/`)
   - `LiteralSegment`: Exact text matches
   - `ParameterSegment`: Variable extraction
   - `OptionSegment`: Option matching with aliases

3. **Route Pattern Parser** (`src/Cocona.Core/Routing/RoutePatternParser.cs`)
   - Parses route strings into structured routes
   - Handles alias syntax (`--long|-s`)
   - Calculates specificity scores

4. **Endpoint Collection** (`src/Cocona.Core/Command/RouteBasedResolver/`)
   - Stores and manages route endpoints
   - Handles registration and lookup

## Specificity Scoring

Routes are ordered by specificity to ensure correct matching precedence:

| Element | Score | Example |
|---------|-------|---------|
| Literal segment | +15 | `git`, `commit` |
| Option | +10 | `--amend` |
| Option parameter | +5 | `{msg}` in `--message {msg}` |
| Positional parameter | +2 | `{name}` |
| Catch-all | -20 | `{*args}` |

## Usage Examples

### Basic Route Registration
```csharp
app.AddRoute("git commit --amend", () => Console.WriteLine("Amending commit"));
app.AddRoute("git commit --message {msg}", (string msg) => Console.WriteLine($"Commit: {msg}"));
```

### Option Aliases
```csharp
// Define both long and short forms
app.AddRoute("git commit --message|-m {msg} --no-edit", (string msg) => 
    Console.WriteLine($"Quick commit: {msg}"));
```

### Multi-Level Pass-through
```csharp
// Specific enhancement
app.AddRoute("docker run --enhance-logs {image}", (string image) => { });

// Sub-command fallback
app.AddRoute("docker run {*args}", (string[] args) => { });

// Top-level fallback
app.AddRoute("docker {*args}", (string[] args) => { });
```

## Enhancement Scenarios

Created comprehensive examples in `samples/EnhancementScenarios/` showing:

1. **Git Enhancements**: Auto-formatting, verbose logging
2. **Docker Enhancements**: Auto-logging, resource monitoring
3. **Kubectl Safety**: Confirmation prompts, dry-run defaults
4. **NPM Improvements**: Auto-save detection, security audits
5. **Universal Features**: `--explain` and `--time` for any command

## Migration Path

Applications can adopt route-based commands gradually:

```csharp
var builder = CoconaApp.CreateBuilder(args);

// Enable composite resolver
builder.Services.AddTransient<RouteBasedCommandResolver>();
builder.Services.AddTransient<CoconaCommandResolver>();
builder.Services.AddTransient<ICoconaCommandResolver, CompositeCommandResolver>();

var app = builder.Build();

// Mix traditional and route-based commands
app.AddCommand("old-style", () => { });          // Traditional
app.AddRoute("new-style --modern", () => { });   // Route-based
```

## Testing

All features have been tested with the MigrationTestApp:
- Option order independence works correctly
- Aliases match as expected
- Multi-level pass-through follows specificity rules
- Traditional commands continue to work

## Future Enhancements

While the core functionality is complete, potential future improvements include:

1. **Help Integration**: Generate help for route-based commands
2. **Route Inspection**: APIs to list and debug routes
3. **Performance**: Compile route patterns for faster matching
4. **Constraints**: Support for type constraints like `{id:int}`
5. **Attribute Routing**: `[Route("pattern")]` attribute support

## Conclusion

The route-based command resolver successfully brings the familiar ASP.NET Core routing model to CLI applications. It enables powerful enhancement scenarios while maintaining full compatibility with existing Cocona applications. The implementation is clean, well-tested, and ready for use.