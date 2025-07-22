using Cocona;
using Cocona.Builder;
using Cocona.Command.Dispatcher;
using FluentValidation;
using GettingStarted.MediatorCommands.Commands;
using GettingStarted.MediatorCommands.Handlers;
using GettingStarted.MediatorCommands.Validators;
using Microsoft.Extensions.DependencyInjection;
using TimeWarp.Cocona.Routing;
using TimeWarp.Cocona.Routing.Endpoints;
using TimeWarp.Cocona.Routing.Extensions;
using TimeWarp.Cocona.Routing.Help;
using TimeWarp.Mediator;

var builder = CoconaApp.CreateBuilder(args);

// Add TimeWarp.Mediator
builder.Services.AddSingleton<IMediator, Mediator>();

// Register handlers and validators
builder.Services.AddSingleton<IRequestHandler<CreateUserCommand, CreateUserResponse>, CreateUserHandler>();
builder.Services.AddSingleton<IRequestHandler<CalculateCommand, CalculateResponse>, CalculateHandler>();
builder.Services.AddSingleton<IValidator<CreateUserCommand>, CreateUserValidator>();

// Enable route-based command resolution
builder.Services.AddCoconaRoutingExclusive();

var app = builder.Build();

Console.WriteLine("=== Mediator Commands Sample ===");
Console.WriteLine("This demonstrates both delegate and Mediator command patterns.");
Console.WriteLine();

// 1. Simple delegate-based routes (traditional style)
app.AddRoute("status", () => Console.WriteLine("✓ System is running"), "Check system status");

app.AddRoute("echo {message}", (string message) => 
{
    Console.WriteLine($"Echo: {message}");
}, "Echo a message back");

// 2. Mediator-based routes (command objects)
// The route pattern maps to command properties
app.AddRoute<CreateUserCommand, CreateUserResponse>("user create {name} {email} {age:int}", 
    "Create a new user with validation");

app.AddRoute<CalculateCommand, CalculateResponse>("calc {value1:double} {value2:double} --operation {operation}",
    "Perform calculation (operations: add, subtract, multiply, divide)");

// 3. Help route
app.AddRoute("--help", () => 
{
    var endpointBuilder = app.Services.GetRequiredService<IEndpointCollectionBuilder>();
    var helpProvider = new RouteHelpProvider(endpointBuilder.EndpointCollection);
    helpProvider.ShowHelp();
}, "Show help for all commands");

// Benefits demonstrated:
// 1. Delegate routes: Simple, direct, perfect for basic commands
// 2. Mediator routes: 
//    - Automatic parameter mapping to command properties
//    - Validation through FluentValidation
//    - Testable handlers with DI
//    - Consistent with enterprise patterns
//    - Async execution with cancellation support

app.Run();
return 0;