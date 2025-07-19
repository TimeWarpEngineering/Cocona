using Cocona;

// Luna CLI Example: Enhancing specific sub-commands while passing through others to GHQ
// This demonstrates how to:
// 1. Intercept and enhance specific sub-commands (like 'luna repo clone')
// 2. Pass through all other sub-commands to the underlying tool (GHQ)

var app = CoconaApp.Create();

// Main luna command
app.AddCommand("status", () => Console.WriteLine("Luna status: OK"));
app.AddCommand("version", () => Console.WriteLine("Luna version: 1.0.0"));

// Add root fallback to show how help override works at root level
app.AddFallbackCommand(([Argument] string command, [Argument] string[]? args) =>
{
    if (command == "help")
    {
        Console.WriteLine("🌙 Luna CLI - GHQ Enhanced");
        Console.WriteLine();
        Console.WriteLine("Luna is a wrapper around GHQ that adds enhanced features.");
        Console.WriteLine();
        Console.WriteLine("Commands:");
        Console.WriteLine("  status              Show Luna status");
        Console.WriteLine("  version             Show Luna version");
        Console.WriteLine("  repo <command>      Repository management (enhanced)");
        Console.WriteLine("  config <command>    Configuration management");
        Console.WriteLine();
        Console.WriteLine("Examples:");
        Console.WriteLine("  luna repo clone https://github.com/user/repo    # Enhanced clone");
        Console.WriteLine("  luna repo list                                   # List repos (via GHQ)");
        Console.WriteLine();
        Console.WriteLine("Use 'luna <command> --help' for more information on a command.");
        return 0;
    }
    
    Console.WriteLine($"Unknown command: {command}");
    Console.WriteLine("Try 'luna --help' for usage information.");
    return 1;
}, overrideBuiltInHelp: true);

// Add the repo sub-command group
app.AddSubCommand("repo", x =>
{
    // Enhanced clone command - we intercept this one
    x.AddCommand("clone", ([Argument] string repository) =>
    {
        Console.WriteLine($"🌙 Luna Enhanced Clone: {repository}");
        Console.WriteLine("🚀 Setting up pre-commit hooks...");
        Console.WriteLine("📦 Installing dependencies...");
        
        // After our enhancements, still call GHQ
        var result = ExecuteGhq($"get {repository}");
        
        Console.WriteLine("✨ Luna enhancements complete!");
        return result;
    })
    .WithDescription("Enhanced clone with Luna features");
    
    // Fallback for all other repo commands - pass through to GHQ
    // Enable help override to provide unified help experience
    x.AddFallbackCommand(([Argument] string command, [Argument] string[]? args) =>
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
        
        return ExecuteGhq(ghqArgs);
    }, overrideBuiltInHelp: true);  // Enable help override
});

// Add other sub-command groups that might be enhanced later
app.AddSubCommand("config", x =>
{
    x.AddCommand("show", () => 
    {
        Console.WriteLine("Luna Configuration:");
        Console.WriteLine("  ghq.root: ~/repos");
        Console.WriteLine("  luna.enhanced: true");
    });
    
    // All other config commands pass through
    x.AddFallbackCommand(([Argument] string command, [Argument] string[]? args) =>
    {
        Console.WriteLine($"🔄 Passing through config command to underlying tool: {command}");
        // Could pass to git config or another tool
        return 0;
    });
});

await app.RunAsync();

// Helper method to simulate GHQ execution
static int ExecuteGhq(string arguments)
{
    // Simulate GHQ execution for demonstration purposes
    Console.WriteLine($"[Simulating GHQ execution: ghq {arguments}]");
    
    // Simulate different GHQ commands
    if (arguments.StartsWith("get "))
    {
        var repo = arguments.Substring(4);
        Console.WriteLine($"[GHQ would clone repository: {repo}]");
        Console.WriteLine($"[GHQ would create directory: ~/ghq/{GetRepoPath(repo)}]");
    }
    else if (arguments == "list")
    {
        Console.WriteLine("[GHQ would list repositories:]\n  github.com/user/repo1\n  github.com/user/repo2");
    }
    else if (arguments == "root")
    {
        Console.WriteLine("[GHQ would show root directory: ~/ghq]");
    }
    else
    {
        Console.WriteLine($"[GHQ would execute command: {arguments}]");
    }
    
    return 0; // Simulate successful execution
}

// Helper to extract repo path from URL
static string GetRepoPath(string url)
{
    // Simple extraction for demo purposes
    if (url.StartsWith("https://"))
        return url.Substring(8);
    if (url.StartsWith("http://"))
        return url.Substring(7);
    return url;
}

/*
Usage Examples:

# Enhanced clone command (intercepted by Luna)
$ luna repo clone https://github.com/user/repo
🌙 Luna Enhanced Clone: https://github.com/user/repo
🚀 Setting up pre-commit hooks...
📦 Installing dependencies...
[GHQ output here]
✨ Luna enhancements complete!

# Other repo commands pass through to GHQ
$ luna repo list
🔄 Passing through to GHQ: repo list
[GHQ list output]

$ luna repo root
🔄 Passing through to GHQ: repo root
[GHQ root output]

# Luna's own commands
$ luna status
Luna status: OK

$ luna config show
Luna Configuration:
  ghq.root: ~/repos
  luna.enhanced: true
*/