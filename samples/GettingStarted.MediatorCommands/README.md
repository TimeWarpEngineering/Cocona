# Mediator Commands Sample

This sample demonstrates how to use both delegate-based and Mediator-based command patterns with TimeWarp.Cocona.Routing.

## Two Approaches Side-by-Side

### 1. Delegate-Based Routes (Simple)

Perfect for simple commands that don't need validation or complex logic:

```csharp
app.AddRoute("status", () => Console.WriteLine("✓ System is running"));
app.AddRoute("echo {message}", (string message) => Console.WriteLine($"Echo: {message}"));
```

### 2. Mediator-Based Routes (Enterprise)

Ideal for complex commands that need validation, DI, and testability:

```csharp
app.AddRoute<CreateUserCommand>("user create {name} {email} {age:int}");
```

## Project Structure

```
GettingStarted.MediatorCommands/
├── Commands/
│   ├── CreateUserCommand.cs    # Command with request/response
│   └── CalculateCommand.cs      # Another command example
├── Handlers/
│   ├── CreateUserHandler.cs    # Business logic with validation
│   └── CalculateHandler.cs     # Simple calculation logic
├── Validators/
│   └── CreateUserValidator.cs  # FluentValidation rules
└── Program.cs                   # Route registration
```

## Running the Examples

### Delegate Commands
```bash
# Simple status check
dotnet run -- status

# Echo a message
dotnet run -- echo "Hello World"
```

### Mediator Commands
```bash
# Create user (with validation)
dotnet run -- user create "John Doe" "john@example.com" 25

# Try invalid data to see validation
dotnet run -- user create "" "invalid-email" 200

# Calculator
dotnet run -- calc 10 5 --operation add
dotnet run -- calc 20 4 --operation divide
```

## Key Benefits of Mediator Pattern

1. **Automatic Parameter Mapping**: Route parameters automatically map to command properties
2. **Built-in Validation**: FluentValidation integrates seamlessly
3. **Dependency Injection**: Handlers can inject any registered service
4. **Testability**: Commands and handlers are easily unit tested
5. **Consistency**: Same pattern as your APIs and Blazor state management

## When to Use Which?

**Use Delegates when:**
- Command is simple (1-2 lines)
- No validation needed
- No complex dependencies
- Quick scripts or utilities

**Use Mediator when:**
- Business logic is complex
- Validation is required
- Need to inject services
- Want consistency with other layers
- Building enterprise applications

## How It Works

1. Route pattern `{name} {email} {age:int}` maps to command properties
2. Command object is created and populated automatically
3. Mediator sends command to appropriate handler
4. Handler can validate, process, and return response
5. Response is displayed to user

This gives you the best of both worlds - simplicity when you need it, power when you require it.