using Cocona;
using Cocona.Command;
using Cocona.Command.RouteBasedResolver;
using Microsoft.Extensions.DependencyInjection;

// This app demonstrates traditional Cocona commands that should continue
// working when we introduce the composite resolver

var builder = CoconaApp.CreateBuilder(args);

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

app.Run();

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