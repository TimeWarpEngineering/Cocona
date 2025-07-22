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