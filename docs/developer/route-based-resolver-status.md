# Route-Based Command Resolver Status

## Current State (as of latest commit)

### What's Working

1. **Route Matching Core**
   - ✅ Literal segments match exactly (e.g., "git", "commit")
   - ✅ Parameter segments extract values (e.g., "{name}" extracts "feature-x")
   - ✅ Option segments match options (e.g., "--amend", "-m")
   - ✅ Option value extraction (e.g., "--message {msg}" extracts msg="test")
   - ✅ Catch-all patterns (e.g., "{*args}" captures all remaining arguments)
   - ✅ Route specificity ordering (more specific routes match first)

2. **Architecture**
   - ✅ Segment-based design with proper abstractions:
     - `RouteSegment` (abstract base)
     - `LiteralSegment` - matches exact strings
     - `ParameterSegment` - extracts values (including catch-all with `IsCatchAll`)
     - `OptionSegment` - matches options with support for short/long/grouped
   - ✅ `ParsedRoute` with proper separation of positional vs option segments
   - ✅ `RouteBasedCommandResolver` implementing `ICoconaCommandResolver`
   - ✅ `CompositeCommandResolver` for gradual migration
   - ✅ Integration with Cocona's DI system

3. **Current Implementation Details**
   - Route matching is "echo only" - we return a dummy `CommandDescriptor` that just logs what was matched
   - This is intentional for testing route matching independently from command execution
   - The `ConvertToCommandDescriptor` method (line 241) is where real command building would happen

### What's NOT Working Yet

1. **Option Normalization** (TODO #4)
   - Order independence: `--amend -m "test"` should match same as `-m "test" --amend`
   - Currently options must be in the exact order specified in the route pattern

2. **Option Aliases** (part of TODO #4)
   - Short/long option equivalence (e.g., `-m` and `--message`)
   - Not implemented yet

3. **Actual Command Execution**
   - We're only doing route matching, not building proper `CommandDescriptor` objects
   - The matched handler can't actually be invoked properly yet

4. **Pass-through at Multiple Levels** (TODO #5)
   - Need to support patterns like:
     ```
     docker run --enhance-logs {image}
     docker run {*passthrough}
     docker {*passthrough}
     ```

5. **Help System Integration**
   - Route-based commands don't appear in help
   - No way to list all available routes

## Key Code Locations

### Core Files
- `/src/Cocona.Core/Command/RouteBasedResolver/RouteBasedCommandResolver.cs` - Main resolver
- `/src/Cocona.Core/Command/RouteBasedResolver/CompositeCommandResolver.cs` - Migration support
- `/src/Cocona.Core/Routing/` - All routing data structures
  - `RouteSegment.cs` - Abstract base for segments
  - `LiteralSegment.cs` - Exact string matching
  - `ParameterSegment.cs` - Value extraction (including catch-all)
  - `OptionSegment.cs` - Option matching
  - `ParsedRoute.cs` - Parsed route representation
  - `RouteEndpoint.cs` - Route with handler
  - `RoutePatternParser.cs` - Parses route strings into ParsedRoute

### Test/Sample Files
- `/samples/MigrationTestApp/Program.cs` - Test app with both old and new style commands
- `/samples/RouteBasedResolver/test-scenarios.sh` - Comprehensive test scenarios
- `/docs/developer/route-based-command-resolver.md` - Original design document

## Important Design Decisions

1. **Options are NOT positional**
   - Options can appear in any order after positional arguments
   - `PositionalTemplate` contains only literals and parameters
   - `OptionSegments` are separate and checked after positional matching

2. **Catch-all MUST be last**
   - If a route has a catch-all parameter, it must be the last segment
   - Catch-all consumes ALL remaining arguments (including options)

3. **Echo-first approach**
   - We intentionally return dummy CommandDescriptors
   - This lets us test route matching without implementing full command building
   - See `ConvertToCommandDescriptor` method

4. **No "StartsWith('-')" in segment logic**
   - Use segment types to determine what is an option
   - OptionSegment knows how to identify options properly

## Current Test Results

Working examples:
```bash
# Simple routes
git status                    # ✅ Matches "git status"
git branch feature-x          # ✅ Matches "git branch {name}", extracts name=feature-x

# Routes with options
git commit --amend            # ✅ Matches "git commit --amend"
git commit --message test     # ✅ Matches "git commit --message {msg}", extracts msg=test

# Catch-all routes
docker run nginx              # ✅ Matches "docker {*args}", extracts args="run nginx"
docker run -d -p 8080:80 nginx # ✅ Matches "docker {*args}", extracts args="run -d -p 8080:80 nginx"
```

Not working yet:
```bash
# Option order independence
git commit -m "test" --amend  # ❌ No route matches (would need to match "git commit --amend")

# Option aliases
git commit -m "test"          # ❌ No route for short form (only have --message)
```

## Next Steps

1. **Immediate** - Run through test-scenarios.sh and fix any failing tests
2. **Option Normalization** - Implement order-independent option matching
3. **Real Command Building** - Implement proper `ConvertToCommandDescriptor`
4. **Help Integration** - Make route-based commands appear in help
5. **Multi-level Pass-through** - Support enhancement scenarios

## Critical Context for After Memory Compaction

1. **We're using an echo approach** - The route matching works but command execution doesn't. This is intentional.

2. **Don't add StartsWith("-") everywhere** - We have segment types that handle this properly.

3. **Options are separate from positional** - They're stored in different arrays in ParsedRoute.

4. **The test app works** - Use `/samples/MigrationTestApp/Program.cs` to test. It has both old-style and route-based commands.

5. **Debug output is intentional** - The `[MATCHING]`, `[TRYING]`, etc. output helps trace route matching.

## Branch Information
- Branch name: `dispatcher-experiment`
- Main focus: Route-based command resolution as alternative to hierarchical sub-commands
- Inspired by ASP.NET Core routing patterns