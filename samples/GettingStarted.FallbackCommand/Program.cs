using Cocona;

var app = CoconaApp.Create();

// Regular commands
app.AddCommand("hello", (string name = "World") => Console.WriteLine($"Hello {name}!"))
    .WithDescription("Say hello to someone");

app.AddCommand("goodbye", (string name = "World") => Console.WriteLine($"Goodbye {name}!"))
    .WithDescription("Say goodbye to someone");

// Fallback command to handle unknown commands (async example)
app.AddFallbackCommand(async ([Argument] string command, [Argument] string[]? args) =>
{
    Console.WriteLine($"Unknown command: '{command}'");
    if (args != null && args.Length > 0)
    {
        Console.WriteLine($"Arguments: {string.Join(", ", args)}");
    }
    
    // Simulate async operation (e.g., checking remote command registry)
    Console.WriteLine("\nChecking for command in remote registry...");
    await Task.Delay(500); // Simulate network call
    
    Console.WriteLine("Command not found in remote registry.");
    Console.WriteLine();
    Console.WriteLine("Available commands:");
    Console.WriteLine("  hello    - Say hello to someone");
    Console.WriteLine("  goodbye  - Say goodbye to someone");
    
    // In a real scenario, you might delegate to another tool:
    // var result = await Process.Start(command, args).WaitForExitAsync();
    // return result.ExitCode;
    
    return 1; // Return non-zero to indicate error
});

await app.RunAsync();