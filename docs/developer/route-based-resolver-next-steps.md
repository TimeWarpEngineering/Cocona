# Route-Based Resolver - Next Steps

## Current State

The route-based command resolver is feature-complete for route matching but uses an echo handler for testing. The next major task is implementing real command execution by properly building `CommandDescriptor` objects.

## What's Working

✅ **Route Matching**
- Pattern parsing and matching
- Option order independence  
- Option aliases (`--message|-m`)
- Multi-level pass-through
- Specificity-based ordering
- Parameter extraction

✅ **Integration**
- `CompositeCommandResolver` for migration
- `AddRoute` extension method
- Sample apps demonstrating usage

## What Needs Implementation

### 1. Real Command Building (Priority: HIGH)

**File**: `/src/Cocona.Core/Command/RouteBasedResolver/RouteBasedCommandResolver.cs`  
**Method**: `ConvertToCommandDescriptor` (around line 241)

Currently returns:
```csharp
// Echo handler for testing
return new CommandDescriptor(
    typeof(RouteEchoHandler).GetMethod(nameof(RouteEchoHandler.Echo))!,
    // ... dummy descriptor
);
```

Need to implement:
```csharp
private CommandDescriptor ConvertToCommandDescriptor(RouteEndpoint endpoint, Dictionary<string, string> extractedValues)
{
    // 1. Get the actual handler (Delegate or MethodInfo)
    var handler = endpoint.Handler;
    
    // 2. Build proper CommandDescriptor
    // 3. Map route parameters to command parameters
    // 4. Map route options to command options
    // 5. Handle special parameters like {*args}
}
```

### 2. Parameter Mapping

Route parameters need to map to method parameters:

| Route Pattern | Extracted Value | Method Parameter |
|--------------|-----------------|------------------|
| `{name}` | `name="feature-x"` | `string name` |
| `{count}` | `count="5"` | `int count` |
| `{*args}` | `args="a b c"` | `string[] args` |
| `--message {msg}` | `msg="test"` | `string msg` |

### 3. Handler Types Support

Need to handle different handler registrations:

```csharp
// Delegate handlers (current)
app.AddRoute("git status", () => { });
app.AddRoute("git branch {name}", (string name) => { });

// Future: Method handlers
app.AddRoute("git commit", typeof(GitCommands).GetMethod("Commit"));

// Future: Class-based
[Route("git push")]
public void Push() { }
```

### 4. CommandDescriptor Requirements

A proper `CommandDescriptor` needs:

1. **Method**: The actual method to invoke
2. **Command Name**: Derived from route pattern
3. **Parameters**: Collection of `CommandParameterDescriptor`
   - Name
   - Type  
   - Source (Argument, Option, Service)
   - Order/Position
   - Default value
   - IsRequired

4. **Options**: Collection of `CommandOptionDescriptor`
   - Name (long form)
   - ShortName (short form)
   - ValueType
   - Description

### 5. Implementation Steps

1. **Start Simple**: Get basic delegate handlers working
   ```csharp
   app.AddRoute("git status", () => Console.WriteLine("Status"));
   ```

2. **Add Parameters**: Support route parameters
   ```csharp
   app.AddRoute("git branch {name}", (string name) => Console.WriteLine($"Branch: {name}"));
   ```

3. **Add Options**: Support option values
   ```csharp
   app.AddRoute("git commit --message {msg}", (string msg) => Console.WriteLine($"Commit: {msg}"));
   ```

4. **Add Catch-all**: Support array parameters
   ```csharp
   app.AddRoute("git {*args}", (string[] args) => Console.WriteLine($"Git: {string.Join(" ", args)}"));
   ```

### 6. Testing Strategy

1. **Update MigrationTestApp**: Replace echo handlers with real handlers
2. **Create unit tests**: Test parameter binding scenarios
3. **Test type conversions**: string → int, bool, etc.
4. **Test error cases**: Missing required parameters, type mismatches

### 7. Key Challenges

1. **Parameter Order**: Route parameters may not match method parameter order
2. **Type Conversion**: Need to convert string values to parameter types
3. **Optional Parameters**: Handle default values correctly
4. **Array Parameters**: Special handling for `{*args}`
5. **Service Parameters**: Some parameters come from DI

### 8. Code Locations

- **ConvertToCommandDescriptor**: Main implementation point
- **CommandDescriptor**: See what it expects
- **CoconaParameterBinder**: Reference for parameter binding
- **CommandParameterDescriptor**: Parameter metadata structure
- **CommandOptionDescriptor**: Option metadata structure

### 9. Success Criteria

When complete, this should work:

```csharp
var builder = CoconaApp.CreateBuilder(args);
// ... register resolvers ...
var app = builder.Build();

// These should execute real code, not echo
app.AddRoute("git status", () => Console.WriteLine("On branch main"));
app.AddRoute("git branch {name}", (string name) => CreateBranch(name));
app.AddRoute("git commit --message {msg}", (string msg) => Commit(msg));
app.AddRoute("docker {*args}", (string[] args) => RunDocker(args));

app.Run();
```

## Starting Point

1. Read the existing `ConvertToCommandDescriptor` method
2. Study how `CommandDescriptor` is constructed elsewhere in Cocona
3. Look at `CoconaCommandProvider` for examples
4. Start with the simplest case: parameterless delegate
5. Build up to more complex scenarios

The route matching foundation is solid - this is just connecting it to Cocona's existing command execution pipeline!