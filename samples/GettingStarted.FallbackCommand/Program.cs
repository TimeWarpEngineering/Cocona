using Cocona;

var app = CoconaApp.Create();

// Regular commands
app.AddCommand("hello", (string name = "World") => Console.WriteLine($"Hello {name}!"))
    .WithDescription("Say hello to someone");

app.AddCommand("goodbye", (string name = "World") => Console.WriteLine($"Goodbye {name}!"))
    .WithDescription("Say goodbye to someone");

// Fallback command to handle unknown commands
app.AddCommand("fallback", ([Argument] string command, [Argument] string[]? args) =>
{
    Console.WriteLine($"Unknown command: '{command}'");
    if (args != null && args.Length > 0)
    {
        Console.WriteLine($"Arguments: {string.Join(", ", args)}");
    }
    Console.WriteLine();
    Console.WriteLine("Available commands:");
    Console.WriteLine("  hello    - Say hello to someone");
    Console.WriteLine("  goodbye  - Say goodbye to someone");
    return 1; // Return non-zero to indicate error
})
.WithMetadata(new FallbackCommandAttribute());

await app.RunAsync();