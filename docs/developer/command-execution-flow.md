# Command Execution Flow

## Overview
This document traces the execution flow from `Program.Main()` to command execution, showing where our routing and Mediator integration fits in.

## Flow Diagram

```
Program.Main(args)
├── CoconaApp.CreateBuilder(args)
├── builder.Services.AddCoconaRoutingExclusive()
│   ├── Register: EndpointCollection (singleton)
│   ├── Register: IEndpointCollectionBuilder → DefaultEndpointCollectionBuilder
│   ├── Register: ITypeConverterRegistry → TypeConverterRegistry
│   ├── Register: CommandExecutor
│   └── Replace: ICoconaCommandResolver → RouteBasedCommandResolver
├── var app = builder.Build()
│   └── Creates IHost with all services
├── app.AddRoute<CreateUserCommand>("user create {name} {email} {age:int}")
│   └── Adds RouteEndpoint to EndpointCollection with:
│       ├── RoutePattern: "user create {name} {email} {age:int}"
│       ├── ParsedRoute: (parsed pattern)
│       ├── Handler: Action(() => { }) // DUMMY HANDLER!
│       └── CommandType: typeof(CreateUserCommand)
└── app.Run()
    └── host.RunAsync()
        └── CoconaHostedService.StartAsync()
            ├── Build command dispatcher pipeline:
            │   ├── HandleExceptionAndExitMiddleware
            │   ├── HandleParameterBindExceptionMiddleware
            │   ├── RejectUnknownOptionsMiddleware
            │   ├── CommandFilterMiddleware
            │   ├── InitializeConsoleAppMiddleware
            │   └── CoconaCommandInvokeMiddleware ← EXECUTES COMMANDS
            └── CoconaCommandDispatcher.DispatchAsync(args)
                ├── ICoconaCommandResolver.ParseAndResolve(args)
                │   └── RouteBasedCommandResolver.ParseAndResolve(args)
                │       ├── MatchRoute(args) → finds "user create" endpoint
                │       ├── RouteCommandMapper.ConvertToCommandDescriptor()
                │       │   ├── If CommandType != null:
                │       │   │   └── Creates special CommandDescriptor with metadata
                │       │   └── Else: Creates normal CommandDescriptor
                │       └── Returns CommandResolverResult with matched command
                └── Pipeline executes (each middleware calls next):
                    └── ... (other middlewares) ...
                        └── CoconaCommandInvokeMiddleware.DispatchAsync()
                            ├── Binds parameters from ParsedCommandLine
                            └── method.Invoke(target, parameters) ← CALLS OUR DUMMY HANDLER!
                                └── Action(() => { }) ← BOOM! Parameter mismatch!
```

## The Problem

1. **We register a dummy handler**: `Action(() => { })` because we want Mediator to handle execution
2. **Our CommandExecutionMiddleware is NOT in the pipeline** - it's registered but never used
3. **CoconaCommandInvokeMiddleware tries to execute the dummy handler** → Parameter count mismatch

## Where Our Middleware Should Be

```
Pipeline (what we want):
├── HandleExceptionAndExitMiddleware
├── HandleParameterBindExceptionMiddleware
├── RejectUnknownOptionsMiddleware
├── CommandFilterMiddleware
├── InitializeConsoleAppMiddleware
├── CommandExecutionMiddleware ← OUR MIDDLEWARE (checks if Mediator command)
│   ├── If CommandType in metadata → Execute via Mediator
│   └── Else → Call Next (normal execution)
└── CoconaCommandInvokeMiddleware
```

## The Issue

The pipeline is built inside `CoconaHostedService.StartAsync()`:

```csharp
public Task StartAsync(CancellationToken cancellationToken)
{
    _dispatcherPipelineBuilder
        .UseMiddleware<HandleExceptionAndExitMiddleware>()
        .UseMiddleware<HandleParameterBindExceptionMiddleware>()
        .UseMiddleware<RejectUnknownOptionsMiddleware>()
        .UseMiddleware<CommandFilterMiddleware>()
        .UseMiddleware<InitializeConsoleAppMiddleware>()
        .UseMiddleware<CoconaCommandInvokeMiddleware>();
    // No way to insert our middleware here!
}
```

We created `PipelineBuilderExtensions.UseCommandExecution()` but it's never called because we don't have access to the pipeline builder during startup.

## Solutions

1. **Modify CoconaHostedService** (requires changing Cocona source)
2. **Use a real handler instead of dummy** (simpler, what we should do)
3. **Hook into the pipeline builder somehow** (need to research if possible)

## Current State

- ✅ Routing works (finds the command)
- ✅ Command descriptor is created
- ✅ Parameters are parsed
- ❌ Execution fails because dummy handler has wrong signature
- ❌ Mediator is never invoked