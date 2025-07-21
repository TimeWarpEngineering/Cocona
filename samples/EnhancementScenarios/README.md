# Enhancement Scenarios Sample

This sample demonstrates how to use Cocona's route-based command resolver to enhance existing CLI tools with additional functionality while preserving their original behavior.

## Overview

The route-based resolver allows you to:
- Intercept specific command patterns
- Add functionality before/after the original command
- Pass through unmatched commands to the original tool
- Create wrapper CLIs that enhance multiple tools

## Scenarios Demonstrated

### 1. Git Enhancements

```bash
# Auto-format code before committing
dotnet run -- git commit --auto-format -m "My commit"

# Verbose logging for git push
dotnet run -- git push --verbose-log origin main

# Regular git commands pass through unchanged
dotnet run -- git status
```

### 2. Docker Enhancements

```bash
# Automatically mount log volumes
dotnet run -- docker run --auto-logs nginx

# Run with resource monitoring
dotnet run -- docker run --monitor redis

# Smart caching for builds
dotnet run -- docker build --smart-cache -t myapp .

# Regular docker commands pass through
dotnet run -- docker ps
```

### 3. Kubectl Safety Features

```bash
# Require confirmation for deletes
dotnet run -- kubectl delete --confirm pod my-pod

# Dry-run by default in production
dotnet run -- kubectl apply --production -f deployment.yaml

# Regular kubectl commands pass through
dotnet run -- kubectl get pods
```

### 4. NPM Enhancements

```bash
# Auto-detect dev dependencies
dotnet run -- npm install --auto-save jest

# Security audit before install
dotnet run -- npm install --secure express

# Regular npm commands pass through
dotnet run -- npm run build
```

### 5. Universal Enhancements

```bash
# Explain what any command will do
dotnet run -- git --explain commit -m "test"
dotnet run -- docker --explain run nginx

# Time any command execution
dotnet run -- npm --time install
dotnet run -- docker --time build -t myapp .
```

## How It Works

1. **Route Registration**: Each enhancement registers a specific route pattern
2. **Specificity Matching**: More specific routes (with options) match before general ones
3. **Pass-through Patterns**: Catch-all routes (`{*args}`) handle unmatched commands
4. **Process Execution**: Enhanced commands can modify behavior before calling the real tool

## Key Patterns

### Enhancement Pattern
```csharp
// Specific enhancement
app.AddRoute("tool command --enhance {*args}", (string[] args) => {
    // Add your enhancement
    Process.Start("tool", $"command {string.Join(" ", args)}")?.WaitForExit();
});

// Pass through everything else
app.AddRoute("tool {*args}", (string[] args) => {
    Process.Start("tool", string.Join(" ", args))?.WaitForExit();
});
```

### Multi-Level Pass-through
```csharp
// Most specific - enhance particular sub-command with option
app.AddRoute("tool subcmd --option {value}", handler1);

// Less specific - pass through other subcmd variations  
app.AddRoute("tool subcmd {*args}", handler2);

// Least specific - pass through other tool commands
app.AddRoute("tool {*args}", handler3);
```

## Benefits

1. **Non-invasive**: Original tools remain unchanged
2. **Composable**: Stack multiple enhancements
3. **Selective**: Only intercept what you need
4. **Maintainable**: Clear route patterns show what's enhanced
5. **Testable**: Each enhancement is isolated

## Production Considerations

- Use full paths to executables for security
- Handle process exit codes appropriately
- Consider async execution for long-running commands
- Add proper error handling and logging
- Validate inputs before passing to system commands