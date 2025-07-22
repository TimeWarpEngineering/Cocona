using Cocona;
using GettingStarted.RouteOrganization.Commands;
using GettingStarted.RouteOrganization.Services;
using Microsoft.Extensions.DependencyInjection;
using TimeWarp.Cocona.Routing;
using TimeWarp.Cocona.Routing.Endpoints;
using TimeWarp.Cocona.Routing.Help;

var builder = CoconaApp.CreateBuilder(args);

// Register services for DI
builder.Services.AddSingleton<IConfigurationService, ConfigurationService>();
builder.Services.AddSingleton<IRepository, Repository>();

// Enable route-based command resolution
builder.Services.AddCoconaRoutingExclusive();

var app = builder.Build();

Console.WriteLine("=== Route Organization Sample ===");
Console.WriteLine("This demonstrates organizing command handlers using static classes.");
Console.WriteLine("Commands are grouped by feature area while remaining independent.");
Console.WriteLine();

// Register Git commands - all handlers are static methods
app.AddRoute("git status", GitCommands.Status, "Show the working tree status");
app.AddRoute("git commit --message {message}", GitCommands.Commit, "Record changes to the repository");
app.AddRoute("git branch {name}", GitCommands.Branch, "Create a new branch");
app.AddRoute("git push {remote} {branch}", GitCommands.Push, "Update remote refs");
app.AddRoute("git log --count {count:int}", GitCommands.Log, "Show commit logs");

// Register User commands - demonstrates CRUD-like operations
app.AddRoute("user get {id:int}", UserCommands.Get, "Get user by ID");
app.AddRoute("user list --active-only {activeOnly:bool}", UserCommands.List, "List all users");
app.AddRoute("user create {name} {email}", UserCommands.Create, "Create a new user");
app.AddRoute("user deactivate {id:int}", UserCommands.Deactivate, "Deactivate a user");

// Register Data commands - shows data processing operations
app.AddRoute("data import {file} --format {format}", DataCommands.Import, "Import data from file");
app.AddRoute("data export {file} --format {format} --compress {compress:bool}", DataCommands.Export, "Export data to file");
app.AddRoute("data analyze {dataset}", DataCommands.Analyze, "Analyze a dataset");
app.AddRoute("data transform {input} {output} --operation {operation}", DataCommands.Transform, "Transform data");

// Register Config commands - demonstrates DI with static handlers
app.AddRoute("config get {key}", ConfigCommands.Get, "Get configuration value");
app.AddRoute("config set {key} {value}", ConfigCommands.Set, "Set configuration value");
app.AddRoute("config list", ConfigCommands.List, "List all configuration");
app.AddRoute("config reset", ConfigCommands.Reset, "Reset configuration to defaults");

// Add help route
app.AddRoute("--help", () => 
{
    var endpointBuilder = app.Services.GetRequiredService<IEndpointCollectionBuilder>();
    var helpProvider = new RouteHelpProvider(endpointBuilder.EndpointCollection);
    helpProvider.ShowHelp();
}, "Show help for all commands");

// Benefits of this approach:
// 1. Commands are organized by feature/domain in separate static classes
// 2. Each handler is still independent and testable
// 3. No unnecessary class instantiation (no "controllers")
// 4. Full DI support - services are injected into static methods
// 5. Easy to navigate codebase - find GitCommands for git functionality
// 6. Can still unit test individual handlers
// 7. Can add more command classes as the application grows

app.Run();