using Cocona;

// Class-based Luna example with help override
public class LunaCommands
{
    [Command("status")]
    public void Status()
    {
        Console.WriteLine("Luna status: OK");
    }

    [Command("version")]
    public void Version()
    {
        Console.WriteLine("Luna version: 1.0.0");
    }

    // Root-level fallback with help override
    [FallbackCommand(OverrideBuiltInHelp = true)]
    public int HandleFallback([Argument] string command, [Argument] string[]? args)
    {
        if (command == "help")
        {
            Console.WriteLine("🌙 Luna CLI - GHQ Enhanced (Class-Based)");
            Console.WriteLine();
            Console.WriteLine("Luna is a wrapper around GHQ that adds enhanced features.");
            Console.WriteLine();
            Console.WriteLine("Commands:");
            Console.WriteLine("  status              Show Luna status");
            Console.WriteLine("  version             Show Luna version");
            Console.WriteLine("  repo <command>      Repository management (enhanced)");
            Console.WriteLine();
            Console.WriteLine("Examples:");
            Console.WriteLine("  luna repo clone https://github.com/user/repo    # Enhanced clone");
            Console.WriteLine("  luna repo list                                   # List repos (via GHQ)");
            return 0;
        }
        
        Console.WriteLine($"Unknown command: {command}");
        Console.WriteLine("Try 'luna --help' for usage information.");
        return 1;
    }
}

[HasSubCommands(typeof(RepoCommands), "repo", Description = "Repository management")]
public class LunaWithSubCommands
{
    [Command("status")]
    public void Status() => Console.WriteLine("Luna status: OK");
    
    [Command("version")]  
    public void Version() => Console.WriteLine("Luna version: 1.0.0");
}

public class RepoCommands
{
    [Command("clone")]
    [CommandDescription("Enhanced clone with Luna features")]
    public int Clone([Argument] string repository)
    {
        Console.WriteLine($"🌙 Luna Enhanced Clone: {repository}");
        Console.WriteLine("🚀 Setting up pre-commit hooks...");
        Console.WriteLine("📦 Installing dependencies...");
        
        // Simulate GHQ execution
        Console.WriteLine($"[Simulating GHQ: ghq get {repository}]");
        
        Console.WriteLine("✨ Luna enhancements complete!");
        return 0;
    }

    // Sub-command level fallback with help override
    [FallbackCommand(OverrideBuiltInHelp = true)]
    public int RepoFallback([Argument] string command, [Argument] string[]? args)
    {
        // Handle help requests with unified information
        if (command == "help")
        {
            Console.WriteLine("🌙 Luna Repo Commands (Enhanced)");
            Console.WriteLine();
            Console.WriteLine("Luna-enhanced commands:");
            Console.WriteLine("  clone <repository>    Enhanced clone with pre-commit hooks and dependencies");
            Console.WriteLine();
            Console.WriteLine("GHQ passthrough commands:");
            Console.WriteLine("  list                  List local repositories");
            Console.WriteLine("  root                  Show repositories root");
            Console.WriteLine("  create <repo>         Create a new repository");
            Console.WriteLine("  get <repository>      Clone repository (use 'luna repo clone' for enhanced version)");
            Console.WriteLine();
            Console.WriteLine("All other GHQ commands are passed through directly.");
            Console.WriteLine("For full GHQ help, run: ghq --help");
            return 0;
        }
        
        Console.WriteLine($"🔄 Passing through to GHQ: repo {command}");
        
        // Build the full GHQ command
        var ghqArgs = $"{command}";
        if (args != null && args.Length > 0)
        {
            ghqArgs += " " + string.Join(" ", args.Select(a => $"\"{a}\""));
        }
        
        // Simulate GHQ execution
        Console.WriteLine($"[Simulating GHQ: ghq {ghqArgs}]");
        return 0;
    }
}

/*
Usage Examples:

# To run with single class:
var app = CoconaApp.Create();
app.AddCommands<LunaCommands>();
await app.RunAsync();

# To run with sub-commands:
var app = CoconaApp.Create();
app.AddCommands<LunaWithSubCommands>();
await app.RunAsync();

# Both support help override:
$ luna --help
🌙 Luna CLI - GHQ Enhanced (Class-Based)
...

$ luna repo --help
🌙 Luna Repo Commands (Enhanced)
...
*/