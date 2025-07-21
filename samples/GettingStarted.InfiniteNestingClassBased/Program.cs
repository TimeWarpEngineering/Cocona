using Cocona;

// Example demonstrating infinite nesting of sub-commands using class-based approach
public class Program
{
    public static async Task Main(string[] args)
    {
        // Using builder pattern to allow DI configuration
        // For complex CLI apps with deep nesting, you'll likely need dependency injection
        var builder = CoconaApp.CreateBuilder(args);
        
        // Configure services/DI here
        // builder.Services.AddSingleton<IGitService, GitService>();
        // builder.Services.AddScoped<IFeatureManager, FeatureManager>();
        // builder.Services.AddHttpClient();
        
        var app = builder.Build();
        app.AddCommands<RootCommands>();
        await app.RunAsync();
        
        // Alternative one-liner approach (no DI configuration possible):
        // await CoconaApp.RunAsync<RootCommands>(args);
    }
}

// Root level commands with git sub-command
[HasSubCommands(typeof(GitCommands), "git", Description = "Git integration")]
public class RootCommands
{
    [Command("status")]
    public void Status() => Console.WriteLine("Root status");

    [Command("help")]
    public void Help([Argument] string? command = null)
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
    }

    [FallbackCommand]
    public int HandleRootFallback([Argument] string cmd, [Argument] string[]? args)
    {
        if (cmd == "?" || cmd == "h")
        {
            Console.WriteLine("❓ Quick Help: Use 'app help' or 'app --help'");
            return 0;
        }
        
        Console.WriteLine($"Root fallback: {cmd}");
        Console.WriteLine("💡 Try: app help");
        return 1;
    }
}

// Level 1: Git commands with remote sub-command
[HasSubCommands(typeof(RemoteCommands), "remote", Description = "Remote repository management")]
public class GitCommands
{
    [Command("status")]
    public void Status() => Console.WriteLine("Git status");

    [FallbackCommand]
    public int HandleGitFallback([Argument] string cmd, [Argument] string[]? args)
    {
        Console.WriteLine($"Level 1 fallback: git {cmd}");
        return 0;
    }
}

// Level 2: Git remote commands with origin sub-command
[HasSubCommands(typeof(OriginCommands), "origin", Description = "Origin remote management")]
public class RemoteCommands
{
    [Command("list")]
    public void List() => Console.WriteLine("Git remote list");

    [FallbackCommand]
    public int HandleRemoteFallback([Argument] string cmd, [Argument] string[]? args)
    {
        Console.WriteLine($"Level 2 fallback: git remote {cmd}");
        return 0;
    }
}

// Level 3: Git remote origin commands with branch sub-command
[HasSubCommands(typeof(BranchCommands), "branch", Description = "Branch management")]
public class OriginCommands
{
    [Command("show")]
    public void Show() => Console.WriteLine("Git remote origin show");

    [FallbackCommand]
    public int HandleOriginFallback([Argument] string cmd, [Argument] string[]? args)
    {
        Console.WriteLine($"Level 3 fallback: git remote origin {cmd}");
        return 0;
    }
}

// Level 4: Git remote origin branch commands with feature sub-command
[HasSubCommands(typeof(FeatureCommands), "feature", Description = "Feature branch management")]
public class BranchCommands
{
    [Command("list")]
    public void List() => Console.WriteLine("Git remote origin branch list");

    [FallbackCommand]
    public int HandleBranchFallback([Argument] string cmd, [Argument] string[]? args)
    {
        Console.WriteLine($"Level 4 fallback: git remote origin branch {cmd}");
        return 0;
    }
}

// Level 5: Git remote origin branch feature commands
public class FeatureCommands
{
    [Command("create")]
    public void Create([Argument] string name)
    {
        Console.WriteLine($"Creating feature branch: {name}");
    }

    [FallbackCommand]
    public int HandleFeatureFallback([Argument] string cmd, [Argument] string[]? args)
    {
        Console.WriteLine($"Level 5 fallback: git remote origin branch feature {cmd}");
        return 0;
    }
}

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

# Custom help command
$ app help
🚀 Enhanced Help
Built-in commands: status, git
Use 'app help <command>' for detailed help
Use 'app --help' for standard help

# Quick help shortcuts
$ app ?
❓ Quick Help: Use 'app help' or 'app --help'
*/