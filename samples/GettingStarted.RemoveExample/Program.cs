using Cocona;

// Example: Implementing dual behavior for a command
// - "app remove" (no args) → runs enhanced interactive mode  
// - "app remove pattern -flags" → pass through to underlying tool (gwq)

var app = CoconaApp.Create();
app.AddCommands<LunaCommands>();
await app.RunAsync();

[HasSubCommands(typeof(RemoveSubCommands), "remove", Description = "Remove repositories")]
public class LunaCommands
{
    [Command("status")]
    public void Status() => Console.WriteLine("App status: OK");
}

public class RemoveSubCommands
{
    // Primary command handles "app remove" with no arguments
    [PrimaryCommand]
    [Command(Description = "Interactive removal with enhanced features")]
    public int RemoveInteractive()
    {
        Console.WriteLine("🌙 Enhanced Remove (Interactive Mode)");
        Console.WriteLine("📋 Select repositories to remove:");
        Console.WriteLine("  1. github.com/user/old-project");
        Console.WriteLine("  2. github.com/user/archived-repo");
        Console.WriteLine("  3. github.com/user/temp-test");
        Console.WriteLine();
        Console.WriteLine("✨ Enhanced features:");
        Console.WriteLine("  - Backup before removal");
        Console.WriteLine("  - Clean up related configs");
        Console.WriteLine("  - Update workspace settings");
        Console.WriteLine();
        Console.WriteLine("[Interactive selection would happen here]");
        return 0;
    }

    // Fallback command handles "app remove <pattern> [args...]"
    [FallbackCommand]
    public int RemoveWithPattern([Argument] string pattern, [Argument] string[]? args)
    {
        Console.WriteLine($"🔄 Passing through to GWQ: remove {pattern}");
        
        if (args != null && args.Length > 0)
        {
            Console.WriteLine($"   Additional args: {string.Join(" ", args)}");
        }
        
        // Would execute: gwq remove {pattern} {args}
        Console.WriteLine($"[Would execute: gwq remove {pattern} {string.Join(" ", args ?? Array.Empty<string>())}]");
        return 0;
    }
}