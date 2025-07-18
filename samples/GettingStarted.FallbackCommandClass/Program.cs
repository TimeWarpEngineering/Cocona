using Cocona;
using Cocona.CommandLine;

CoconaApp.Run<Program>();

public partial class Program
{
    [Command(Description = "Say hello to someone")]
    public void Hello(string name = "World")
    {
        Console.WriteLine($"Hello {name}!");
    }

    [Command(Description = "Say goodbye to someone")]
    public void Goodbye(string name = "World")
    {
        Console.WriteLine($"Goodbye {name}!");
    }

    [FallbackCommand]
    [IgnoreUnknownOptions]
    public int HandleUnknownCommand(
        [Argument(Description = "The command that was not found")] string command,
        [Argument(Description = "Additional arguments")] string[]? args = null,
        [FromService] ICoconaCommandLineArgumentProvider? commandLineProvider = null)
    {
        Console.WriteLine($"Unknown command: '{command}'");
        
        if (args != null && args.Length > 0)
        {
            Console.WriteLine($"Arguments: {string.Join(", ", args)}");
        }

        // If we have access to the raw command line, show all options too
        if (commandLineProvider != null)
        {
            var allArgs = commandLineProvider.GetArguments();
            var options = allArgs.Where(arg => arg.StartsWith("-")).ToList();
            if (options.Any())
            {
                Console.WriteLine($"Options: {string.Join(", ", options)}");
            }
        }

        Console.WriteLine();
        Console.WriteLine("Available commands:");
        Console.WriteLine("  hello    - Say hello to someone");
        Console.WriteLine("  goodbye  - Say goodbye to someone");
        
        return 1; // Return non-zero to indicate error
    }
}