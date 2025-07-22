using Cocona;
using Microsoft.Extensions.DependencyInjection;
using TimeWarp.Cocona.Routing;
using TimeWarp.Cocona.Routing.Endpoints;
using TimeWarp.Cocona.Routing.Help;

var builder = CoconaApp.CreateBuilder(args);

// Enable route-based command resolution with fallback to traditional commands
builder.Services.AddCoconaRouting();

var app = builder.Build();

Console.WriteLine("=== TimeWarp.Cocona.Routing Migration Sample ===");
Console.WriteLine("This demonstrates both routing and traditional commands working together.");
Console.WriteLine();

// Add some route-based commands
app.AddRoute("status", () => Console.WriteLine("Route: status command"), "Show application status");
app.AddRoute("git status", () => Console.WriteLine("Route: git status"), "Show the working tree status");
app.AddRoute("git commit --message {message}", (string message) => 
    Console.WriteLine($"Route: git commit --message \"{message}\""), "Commit changes with a message");

// Add help as a regular route - shows all available routes
app.AddRoute("--help", () => 
{
    var endpointBuilder = app.Services.GetRequiredService<IEndpointCollectionBuilder>();
    var helpProvider = new RouteHelpProvider(endpointBuilder.EndpointCollection);
    helpProvider.ShowHelp();
}, "Show help for all commands");

// You can also add specific help for individual commands
app.AddRoute("git --help", () => Console.WriteLine("Git commands: status, commit, push, pull"), "Show help for git commands");
app.AddRoute("git status --help", () => Console.WriteLine("git status - Show the working tree status"), "Show help for git status");

// Test type conversion with route constraints
app.AddRoute("user get {id:int}", (int id) => 
{
    Console.WriteLine($"Route: Getting user with ID: {id} (type: {id.GetType().Name})");
}, "Get user by numeric ID");

app.AddRoute("event schedule {date:datetime}", (DateTime date) => 
{
    Console.WriteLine($"Route: Scheduling event for: {date:yyyy-MM-dd HH:mm:ss}");
}, "Schedule an event for a specific date/time");

app.AddRoute("api delay {duration:timespan}", (TimeSpan duration) => 
{
    Console.WriteLine($"Route: Setting API delay to: {duration}");
}, "Set API delay duration");

app.AddRoute("data process {value:double}", (double value) => 
{
    Console.WriteLine($"Route: Processing value: {value:F2} (type: {value.GetType().Name})");
}, "Process a floating-point value");

app.AddRoute("config set {enabled:bool}", (bool enabled) => 
{
    Console.WriteLine($"Route: Setting config enabled: {enabled}");
}, "Enable or disable configuration");

app.AddRoute("session restore {id:guid}", (Guid id) => 
{
    Console.WriteLine($"Route: Restoring session: {id}");
}, "Restore a session by GUID");

// Add traditional Cocona commands
app.AddCommand("version", () => Console.WriteLine("Traditional: version command"));
app.AddCommand("help", () => Console.WriteLine("Traditional: help command"));
app.AddCommand("test", (string name = "World") => 
    Console.WriteLine($"Traditional: Hello {name}!"));

// Add a sub-command in traditional style
app.AddSubCommand("docker", x =>
{
    x.AddCommand("ps", () => Console.WriteLine("Traditional: docker ps"));
    x.AddCommand("images", () => Console.WriteLine("Traditional: docker images"));
});

app.Run();