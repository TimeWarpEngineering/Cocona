# Route-Based Resolver - Remaining Implementation Tasks

*Last Updated: 2025-07-22*

This document details the features that still need to be implemented in the route-based command resolver system.

## Overview of Current State

### What's Working ✅
- **Route Matching**: Commands like `git commit --amend` are correctly matched
- **Parameter Extraction**: Values like `{name}` and `{*args}` are extracted
- **Command Execution**: The actual delegate/method is called with parameters
- **Basic Integration**: `app.AddRoute()` works and commands execute

### What's Missing ❌
The following features need implementation to achieve feature parity with traditional Cocona commands.

---

## 1. Help System Integration (HIGH PRIORITY)

### The Problem
When you run `myapp --help`, route-based commands don't appear in the output:

```bash
$ dotnet run -- --help
Usage: MigrationTestApp [command]

Commands:
  status      # Traditional command shows up
  greet       # Traditional command shows up
  # Route commands like "git status" are missing!

Options:
  -h, --help    Show help message
```

### Why This Matters
Users can't discover available route commands without documentation. This is a critical usability issue.

### What Needs Implementation
1. **Make route commands visible in help**
   ```csharp
   // This command should appear in --help output
   app.AddRoute("git status", () => Console.WriteLine("On branch main"));
   ```

2. **Support descriptions for routes**
   ```csharp
   // Need a way to add descriptions
   app.AddRoute("git status", () => { })
       .WithDescription("Show the working tree status");
   ```

3. **Group related commands**
   ```csharp
   // Should appear under a "Git Commands" section in help
   app.AddRoute("git status", () => { });
   app.AddRoute("git commit", () => { });
   app.AddRoute("git push", () => { });
   ```

### Implementation Hints
- Modify `CoconaHelpMessageBuilder` to include route endpoints
- Add route commands to `CommandCollection` so help system can see them
- Look at how `BuiltInPrimaryCommand.ShowDefaultMessage` works

---

## 2. Type Conversion Support (HIGH PRIORITY)

### The Problem
Currently, all route parameters are strings. This means you can't do this:

```csharp
// This won't work properly - count will always be a string!
app.AddRoute("repeat {count} {message}", (int count, string message) => 
{
    for (int i = 0; i < count; i++)  // Error: can't compare string to int
    {
        Console.WriteLine(message);
    }
});
```

### Current Limitation Examples

```csharp
// ❌ Currently broken - all parameters are strings
app.AddRoute("delay {seconds}", (int seconds) => Thread.Sleep(seconds * 1000));
app.AddRoute("verbose {enabled}", (bool enabled) => SetVerbose(enabled));
app.AddRoute("schedule {date}", (DateTime date) => ScheduleTask(date));

// ✅ Only string parameters work
app.AddRoute("greet {name}", (string name) => Console.WriteLine($"Hello {name}"));
```

### What Needs Implementation
1. **Basic type conversion**
   ```csharp
   // When user runs: myapp delay 5
   // Should convert "5" (string) to 5 (int)
   app.AddRoute("delay {seconds}", (int seconds) => { });
   ```

2. **Common type support**
   - `int`, `long`, `double`, `decimal`
   - `bool` (true/false, yes/no, 1/0)
   - `DateTime`, `DateTimeOffset`
   - `Guid`
   - Enums

3. **Error handling**
   ```bash
   $ myapp delay abc
   Error: Cannot convert 'abc' to type 'int' for parameter 'seconds'
   ```

### Implementation Hints
- Cocona already has type conversion in `CoconaParameterBinder`
- Look at `SimpleTypeConverter` and `CoconaValueConverter`
- The conversion happens during parameter binding, not route matching

---

## 3. Advanced Handler Types (MEDIUM PRIORITY)

### The Problem
Currently, only inline delegates work with routes:

```csharp
// ✅ This works
app.AddRoute("git status", () => Console.WriteLine("Status"));

// ❌ These don't work yet
app.AddRoute("git status", typeof(GitCommands).GetMethod("Status"));
app.AddRoute("git status", new GitCommands().Status);
```

### What Needs Implementation

1. **Method handlers**
   ```csharp
   public class GitCommands
   {
       public void Status()
       {
           Console.WriteLine("On branch main");
       }
   }
   
   // Should be able to do this
   app.AddRoute("git status", typeof(GitCommands).GetMethod("Status"));
   ```

2. **Route attributes on classes**
   ```csharp
   [RouteCommand]  // Mark class for route-based resolution
   public class GitCommands
   {
       [Route("git status")]
       public void Status() { }
       
       [Route("git commit --message {msg}")]
       public void Commit(string msg) { }
   }
   
   // Register all routes from class
   app.AddRouteCommands<GitCommands>();
   ```

3. **Instance method support**
   ```csharp
   var gitService = new GitService(config);
   app.AddRoute("git push", gitService.Push);
   ```

### Implementation Hints
- Need to handle both `Delegate` and `MethodInfo` in `RouteEndpoint`
- For class-based routes, scan for `[Route]` attributes
- Consider dependency injection for class instances

---

## 4. Validation & Error Handling (MEDIUM PRIORITY)

### The Problem
No validation for required parameters or custom validation rules:

```csharp
// If user forgets the name parameter, unclear error
app.AddRoute("greet {name}", (string name) => Console.WriteLine($"Hello {name}"));

// No way to validate parameter values
app.AddRoute("age {years}", (int years) => 
{
    // Want to ensure years is between 0 and 150
});
```

### What Needs Implementation

1. **Required parameter validation**
   ```csharp
   // Should give clear error if name is missing
   app.AddRoute("greet {name}", (string name) => { });
   
   $ myapp greet
   Error: Missing required parameter 'name'
   ```

2. **Validation attributes**
   ```csharp
   app.AddRoute("age {years}", ([Range(0, 150)] int years) => { });
   
   $ myapp age 200
   Error: Parameter 'years' must be between 0 and 150
   ```

3. **Custom validation**
   ```csharp
   app.AddRoute("email {address}", (
       [EmailAddress] string address) => { });
   ```

### Implementation Hints
- Cocona supports validation attributes on parameters
- Look at `CommandParameterValidation` 
- Integrate with existing validation pipeline

---

## 5. Shell Completion (LOW PRIORITY)

### The Problem
Tab completion doesn't work for route commands:

```bash
$ myapp g[TAB]
greet  # Traditional command appears

$ myapp git st[TAB]
# Nothing - route commands don't support completion
```

### What Needs Implementation

1. **Basic command completion**
   ```bash
   $ myapp git [TAB]
   status  commit  push  pull  # Show all git subcommands
   ```

2. **Parameter value completion**
   ```csharp
   app.AddRoute("deploy {environment}", (string environment) => { })
       .WithCompletion("environment", new[] { "dev", "staging", "prod" });
   ```

3. **Dynamic completion**
   ```csharp
   app.AddRoute("checkout {branch}", (string branch) => { })
       .WithCompletion("branch", () => GitService.GetBranches());
   ```

### Implementation Hints
- See `CoconaCompletionCandidates`
- Need to expose routes to the completion system
- Consider how route patterns map to completion tokens

---

## 6. Advanced Route Features (LOW PRIORITY)

### The Problem
Routes are currently simple - no constraints or optional parameters:

```csharp
// Can't specify parameter types in route
app.AddRoute("user {id}", (int id) => { });  // id could be "abc"

// Can't have optional parameters
app.AddRoute("search {query} {page?}", (string query, int page = 1) => { });

// Can't specify defaults in pattern
app.AddRoute("list {count=10}", (int count) => { });
```

### What Needs Implementation

1. **Type constraints**
   ```csharp
   // Only match if id is an integer
   app.AddRoute("user {id:int}", (int id) => { });
   
   // Only match specific patterns
   app.AddRoute("date {when:datetime}", (DateTime when) => { });
   app.AddRoute("id {guid:guid}", (Guid guid) => { });
   ```

2. **Optional parameters**
   ```csharp
   // page is optional, defaults to 1
   app.AddRoute("search {query} {page?}", 
       (string query, int page = 1) => { });
   ```

3. **Default values in patterns**
   ```csharp
   // If count not provided, use 10
   app.AddRoute("list {count=10}", (int count) => { });
   ```

### Implementation Hints
- Need to enhance `RoutePatternParser`
- Constraints affect both matching and parameter binding
- Look at ASP.NET Core routing for inspiration

---

## Priority Rationale

### High Priority
- **Help System**: Users can't use what they can't discover
- **Type Conversion**: Basic functionality - limiting to only strings severely restricts usefulness

### Medium Priority  
- **Advanced Handlers**: Nice to have for better code organization
- **Validation**: Important for robustness but commands work without it

### Low Priority
- **Shell Completion**: Quality of life improvement
- **Advanced Routes**: Edge cases that few users need

---

## Getting Started

The most critical next step is implementing help system integration. Without it, the route-based system is effectively invisible to users. Start by:

1. Making route endpoints visible to the help system
2. Adding description support to routes
3. Ensuring route commands appear in `--help` output

Once help is working, move on to type conversion to make the system actually useful for real-world commands.