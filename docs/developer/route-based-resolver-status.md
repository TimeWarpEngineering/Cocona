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

### Recently Completed Features

1. **Option Order Independence** ✅
   - `--amend -m "test"` now matches same as `-m "test" --amend`
   - Options are checked independently of order after positional matching

2. **Option Aliases** ✅
   - Explicit alias syntax: `--message|-m` in route patterns
   - Short form matching including grouped options (e.g., `-abc` contains `-a`)
   - Avoided automatic inference to prevent collisions

3. **Multi-Level Pass-through** ✅
   - Specificity scoring ensures proper precedence:
     ```
     docker run --enhance-logs {image}  # Specific (score: 5)
     docker run {*passthrough}           # General (score: 10)
     docker {*passthrough}               # Fallback (score: -5)
     ```
   - Works correctly for enhancement scenarios

### What's NOT Working Yet

1. **Actual Command Execution**
   - We're only doing route matching with echo handlers
   - The matched handler can't actually be invoked properly yet
   - This is intentional for testing route matching independently

2. **Help System Integration**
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

Also working:
```bash
# Option order independence
git commit -m "test" --amend  # ✅ Matches "git commit --message {msg} --amend"
git commit --amend -m "test"  # ✅ Same route matches

# Option aliases
git commit -m "test" --no-edit # ✅ Matches "git commit --message|-m {msg} --no-edit"

# Multi-level pass-through
docker run --enhance-logs nginx # ✅ Matches specific enhancement route
docker run -d nginx            # ✅ Falls back to "docker run {*args}"
git push origin main           # ✅ Falls back to "git {*args}"
```

## Next Steps

1. **Real Command Building** - Implement proper `ConvertToCommandDescriptor` for actual execution
2. **Help Integration** - Make route-based commands appear in help
3. **Performance Optimization** - Consider compiling route patterns
4. **Additional Constraints** - Support type constraints like `{id:int}`
5. **Attribute Routing** - Add `[Route("pattern")]` attribute support

## Critical Context for After Memory Compaction

1. **We're using an echo approach** - The route matching works but command execution doesn't. This is intentional.

2. **Don't add StartsWith("-") everywhere** - We have segment types that handle this properly.

3. **Options are separate from positional** - They're stored in different arrays in ParsedRoute.

4. **The test app works** - Use `/samples/MigrationTestApp/Program.cs` to test. It has both old-style and route-based commands.

5. **Debug output is intentional** - The `[MATCHING]`, `[TRYING]`, etc. output helps trace route matching.

## Implementation Status

### Completed ✅
- Route pattern syntax design
- Core route matching with segments
- Option order independence
- Option aliases with explicit syntax
- Multi-level pass-through patterns
- Specificity-based route ordering
- Echo-based testing approach
- Composite resolver for migration
- Enhancement scenario examples

### Samples Created
- `/samples/MigrationTestApp/` - Demonstrates hybrid old/new commands
- `/samples/EnhancementScenarios/` - Real-world CLI enhancement examples

## Branch Information
- Branch name: `default-command`
- Main focus: Route-based command resolution as alternative to hierarchical sub-commands
- Inspired by ASP.NET Core routing patterns