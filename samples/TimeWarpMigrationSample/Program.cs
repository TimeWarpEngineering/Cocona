using Cocona;
using TimeWarp.Cocona.Routing;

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