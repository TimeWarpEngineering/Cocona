using Cocona;
using Cocona.Command;
using Cocona.Command.RouteBasedResolver;
using Cocona.CommandLine;
using Cocona.Routing;
using Microsoft.Extensions.DependencyInjection;

// This app demonstrates traditional Cocona commands that should continue
// working when we introduce the composite resolver

var builder = CoconaApp.CreateBuilder(args);

// Register endpoint collection and builder
builder.Services.AddSingleton<EndpointCollection>();
builder.Services.AddSingleton<IEndpointCollectionBuilder, EndpointCollectionBuilder>();

// Register the composite resolver that tries route-based first, then falls back to traditional
builder.Services.AddTransient<RouteBasedCommandResolver>();
builder.Services.AddTransient<CoconaCommandResolver>();
builder.Services.AddTransient<ICoconaCommandResolver>(provider =>
{
    var resolvers = new ICoconaCommandResolver[]
    {
        provider.GetRequiredService<RouteBasedCommandResolver>(),
        provider.GetRequiredService<CoconaCommandResolver>()
    };
    return new CompositeCommandResolver(resolvers);
});

var app = builder.Build();

// Test 1: Simple single command
app.AddCommand("status", () => 
{
    Console.WriteLine("Status: All systems operational");
});

// Test 2: Command with parameters
app.AddCommand("greet", (string name, bool formal = false) => 
{
    if (formal)
        Console.WriteLine($"Good day, {name}.");
    else
        Console.WriteLine($"Hello, {name}!");
});

// Test 3: Multiple commands
app.AddCommand("version", () => Console.WriteLine("Version 1.0.0"));
app.AddCommand("help", () => Console.WriteLine("Available commands: status, greet, version, help"));

// Test 4: Class-based commands
app.AddCommands<FileCommands>();

// Test 5: Sub-commands
app.AddSubCommand("database", x =>
{
    x.AddCommand("migrate", () => Console.WriteLine("Running database migrations..."));
    x.AddCommand("seed", () => Console.WriteLine("Seeding database with test data..."));
    x.AddCommand("reset", () => Console.WriteLine("Resetting database..."));
})
.WithDescription("Database management commands");

// Test 6: Route-based commands (NEW!)
Console.WriteLine("Adding route-based commands...");
app.AddRoute("git status", () => Console.WriteLine("[ROUTE] Executed: git status"));
app.AddRoute("git commit --amend", () => Console.WriteLine("[ROUTE] Executed: git commit --amend"));
app.AddRoute("git log --oneline", () => Console.WriteLine("[ROUTE] Executed: git log --oneline"));
app.AddRoute("git commit --message {msg}", (string msg) => Console.WriteLine($"[ROUTE] Commit with message: {msg}"));
app.AddRoute("git commit --message {msg} --amend", (string msg) => Console.WriteLine($"[ROUTE] Amend commit with message: {msg}"));
app.AddRoute("git commit --message|-m {msg} --no-edit", (string msg) => Console.WriteLine($"[ROUTE] Commit with message (alias test): {msg}"));

// Test 7: Route with parameters
app.AddRoute("git branch {name}", (string name) => Console.WriteLine($"[ROUTE] Creating branch: {name}"));

// Test 8: Route with catch-all
app.AddRoute("docker {*args}", (string[] args) => Console.WriteLine($"[ROUTE] Docker passthrough: {string.Join(" ", args)}"));

// Test 9: Multi-level pass-through (enhancement scenario)
app.AddRoute("docker run --enhance-logs {image}", (string image) => Console.WriteLine($"[ROUTE] Enhanced docker run with logging for image: {image}"));
app.AddRoute("docker run {*args}", (string[] args) => Console.WriteLine($"[ROUTE] Docker run passthrough: {string.Join(" ", args)}"));

// Test 10: Git enhancement scenario
app.AddRoute("git commit --verbose --enhanced", () => Console.WriteLine($"[ROUTE] Enhanced git commit with extra features"));
app.AddRoute("git commit {*args}", (string[] args) => Console.WriteLine($"[ROUTE] Git commit passthrough: {string.Join(" ", args)}"));
app.AddRoute("git {*args}", (string[] args) => Console.WriteLine($"[ROUTE] Git passthrough: {string.Join(" ", args)}"));

app.Run();

// Echo handler for testing route matching
public static class RouteEchoHandler
{
    public static void Echo(string routePattern, Dictionary<string, string> extractedValues)
    {
        Console.WriteLine($"[ROUTE MATCHED] Pattern: {routePattern}");
        if (extractedValues.Count > 0)
        {
            Console.WriteLine("[EXTRACTED VALUES]:");
            foreach (var kvp in extractedValues)
            {
                Console.WriteLine($"  {kvp.Key} = {kvp.Value}");
            }
        }
        else
        {
            Console.WriteLine("[NO VALUES EXTRACTED]");
        }
    }
}

public class FileCommands
{
    [Command("list")]
    public void ListFiles([Option('a', Description = "Show all files")] bool all = false)
    {
        Console.WriteLine($"Listing files (all={all}):");
        Console.WriteLine("  file1.txt");
        Console.WriteLine("  file2.txt");
        if (all)
        {
            Console.WriteLine("  .hidden");
        }
    }

    [Command("delete")]
    public void DeleteFile(
        [Argument(Description = "File to delete")] string filename,
        [Option('f', Description = "Force delete")] bool force = false)
    {
        if (force)
            Console.WriteLine($"Force deleting {filename}");
        else
            Console.WriteLine($"Deleting {filename} (use -f to force)");
    }
}