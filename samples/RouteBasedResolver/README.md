# Route-Based Resolver Test Project

This project demonstrates various command routing scenarios that we want to support with a route-based command resolver.

## Overview

Each command handler simply prints what was executed, allowing us to verify which route was matched. This helps us understand the desired behavior before implementing the actual route-based resolver.

## Test Scenarios

1. **Basic Commands**: Simple single-word commands
2. **Sub-Commands**: Multi-segment commands like `git status`
3. **Option-Based Routing**: Routes that match based on specific options
4. **Options with Values**: Routes that extract values from options
5. **Pass-Through Patterns**: Catch-all routes at different levels
6. **Enhancement Scenarios**: Intercepting specific option combinations
7. **Mixed Arguments**: Combining positional args with options
8. **Order Independence**: Same route regardless of option order
9. **Alias Handling**: Short and long option forms
10. **Ultimate Catch-All**: Final fallback for unmatched commands

## Running Tests

```bash
# Run individual scenarios
dotnet run -- git status
dotnet run -- docker run --enhance-logs nginx
dotnet run -- kubectl get pods --watch --enhanced

# Run all test scenarios
./test-scenarios.sh
```

## Current vs Future Behavior

### Current Cocona Behavior
- Commands must be registered hierarchically with sub-command groups
- Options don't participate in command routing
- No built-in pass-through support
- Complex recursive resolution

### Route-Based Behavior (Goal)
- Flat route registration like ASP.NET Core
- Options are part of the route pattern
- Pass-through patterns for wrapping existing CLIs
- Simple, predictable matching based on specificity

## Implementation Plan

1. Create `RouteBasedCommandResolver` implementing `ICoconaCommandResolver`
2. Parse command line into segments and normalized options
3. Match against registered route patterns in specificity order
4. Return first match or unsuccessful result for fallback handling