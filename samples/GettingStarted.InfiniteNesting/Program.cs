using Cocona;

// Example demonstrating infinite nesting of sub-commands with fallback at each level
var app = CoconaApp.Create();

// Root level commands
app.AddCommand("status", () => Console.WriteLine("Root status"));

// Level 1: git
app.AddSubCommand("git", git =>
{
    git.AddCommand("status", () => Console.WriteLine("Git status"));
    
    // Level 2: git remote
    git.AddSubCommand("remote", remote =>
    {
        remote.AddCommand("list", () => Console.WriteLine("Git remote list"));
        
        // Level 3: git remote origin
        remote.AddSubCommand("origin", origin =>
        {
            origin.AddCommand("show", () => Console.WriteLine("Git remote origin show"));
            
            // Level 4: git remote origin branch
            origin.AddSubCommand("branch", branch =>
            {
                branch.AddCommand("list", () => Console.WriteLine("Git remote origin branch list"));
                
                // Level 5: git remote origin branch feature
                branch.AddSubCommand("feature", feature =>
                {
                    feature.AddCommand("create", ([Argument] string name) => 
                        Console.WriteLine($"Creating feature branch: {name}"));
                    
                    // Fallback at level 5
                    feature.AddFallbackCommand(([Argument] string cmd, [Argument] string[]? args) =>
                    {
                        Console.WriteLine($"Level 5 fallback: git remote origin branch feature {cmd}");
                        return 0;
                    });
                });
                
                // Fallback at level 4
                branch.AddFallbackCommand(([Argument] string cmd, [Argument] string[]? args) =>
                {
                    Console.WriteLine($"Level 4 fallback: git remote origin branch {cmd}");
                    return 0;
                });
            });
            
            // Fallback at level 3
            origin.AddFallbackCommand(([Argument] string cmd, [Argument] string[]? args) =>
            {
                Console.WriteLine($"Level 3 fallback: git remote origin {cmd}");
                return 0;
            });
        });
        
        // Fallback at level 2
        remote.AddFallbackCommand(([Argument] string cmd, [Argument] string[]? args) =>
        {
            Console.WriteLine($"Level 2 fallback: git remote {cmd}");
            return 0;
        });
    });
    
    // Fallback at level 1
    git.AddFallbackCommand(([Argument] string cmd, [Argument] string[]? args) =>
    {
        Console.WriteLine($"Level 1 fallback: git {cmd}");
        return 0;
    });
});

// Demonstration: Add a custom help command alongside built-in --help
app.AddCommand("help", ([Argument] string? command) =>
{
    if (string.IsNullOrEmpty(command))
    {
        Console.WriteLine("🚀 Enhanced Help");
        Console.WriteLine("Built-in commands: status, git");
        Console.WriteLine("Use 'app help <command>' for detailed help");
        Console.WriteLine("Use 'app --help' for standard help");
    }
    else
    {
        Console.WriteLine($"🚀 Enhanced help for: {command}");
    }
});

// Root fallback - can intercept help-like patterns
app.AddFallbackCommand(([Argument] string cmd, [Argument] string[]? args) =>
{
    // Intercept question mark for quick help
    if (cmd == "?" || cmd == "h")
    {
        Console.WriteLine("❓ Quick Help: Use 'app help' or 'app --help'");
        return 0;
    }
    
    Console.WriteLine($"Root fallback: {cmd}");
    Console.WriteLine("💡 Try: app help");
    return 1;
});

await app.RunAsync();

/*
Example usage:

# Deep nested command (5 levels)
$ app git remote origin branch feature create my-feature
Creating feature branch: my-feature

# Fallback at level 5
$ app git remote origin branch feature delete
Level 5 fallback: git remote origin branch feature delete

# Fallback at level 3
$ app git remote origin sync
Level 3 fallback: git remote origin sync

# Fallback at level 1
$ app git commit
Level 1 fallback: git commit

# Root fallback
$ app docker run
Root fallback: docker
*/