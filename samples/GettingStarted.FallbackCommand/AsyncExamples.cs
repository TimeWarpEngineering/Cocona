using Cocona;
using System.Diagnostics;

// This file demonstrates various async patterns for FallbackCommand

class AsyncFallbackExamples
{
    // Example 1: Async Task (no return value)
    [FallbackCommand]
    public async Task HandleUnknownCommandTask([Argument] string command, [Argument] string[]? args)
    {
        Console.WriteLine($"[Task] Unknown command: {command}");
        await Task.Delay(100);
        Console.WriteLine("[Task] Processing complete");
    }

    // Example 2: Async Task<int> (returns exit code)
    [FallbackCommand]
    public async Task<int> HandleUnknownCommandTaskInt([Argument] string command, [Argument] string[]? args)
    {
        Console.WriteLine($"[Task<int>] Unknown command: {command}");
        
        // Example: Try to run the command as external process
        try
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = command,
                Arguments = args != null ? string.Join(" ", args) : "",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            
            using var process = Process.Start(startInfo);
            if (process != null)
            {
                await process.WaitForExitAsync();
                return process.ExitCode;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed to execute '{command}': {ex.Message}");
        }
        
        return 1; // Command not found
    }

    // Example 3: Async ValueTask (for high-performance scenarios)
    [FallbackCommand]
    public async ValueTask HandleUnknownCommandValueTask([Argument] string command, [Argument] string[]? args)
    {
        Console.WriteLine($"[ValueTask] Unknown command: {command}");
        
        // ValueTask is useful when the async operation might complete synchronously
        if (command.StartsWith("cached-"))
        {
            // Synchronous path - no allocation
            Console.WriteLine("[ValueTask] Found in cache!");
            return;
        }
        
        // Async path
        await Task.Delay(100);
        Console.WriteLine("[ValueTask] Not in cache, processed asynchronously");
    }

    // Example 4: Async ValueTask<int> (high-performance with exit code)
    [FallbackCommand]
    public async ValueTask<int> HandleUnknownCommandValueTaskInt([Argument] string command, [Argument] string[]? args)
    {
        Console.WriteLine($"[ValueTask<int>] Unknown command: {command}");
        
        // Quick check for known commands
        var quickCommands = new Dictionary<string, int>
        {
            ["quick-success"] = 0,
            ["quick-fail"] = 1,
            ["quick-error"] = 2
        };
        
        if (quickCommands.TryGetValue(command, out var exitCode))
        {
            // Synchronous completion
            Console.WriteLine($"[ValueTask<int>] Quick command, returning {exitCode}");
            return exitCode;
        }
        
        // Async fallback
        Console.WriteLine("[ValueTask<int>] Checking remote registry...");
        await Task.Delay(200);
        Console.WriteLine("[ValueTask<int>] Not found in registry");
        return 127; // Command not found (bash convention)
    }
}

// Example 5: Static Fallback Command (no instance required)
class StaticFallbackExample
{
    [FallbackCommand]
    public static async Task<int> HandleUnknownCommand([Argument] string command, [Argument] string[]? args)
    {
        Console.WriteLine($"[Static] Unknown command: {command}");
        
        // Static methods can still use DI for parameters
        // Example: logging without needing instance data
        await Task.Delay(100);
        
        return 1; // Command not found
    }
}

// Example usage in a minimal API style with async fallback
class MinimalApiAsyncExample
{
    public static void Example()
    {
        var app = CoconaApp.Create();
        
        // Regular commands
        app.AddCommand("sync", () => Console.WriteLine("Synchronous command"));
        app.AddCommand("async", async () => 
        {
            Console.WriteLine("Starting async operation...");
            await Task.Delay(1000);
            Console.WriteLine("Async operation complete!");
        });
        
        // Async fallback that delegates to another program
        app.AddFallbackCommand(async ([Argument] string command, [Argument] string[]? args) =>
        {
            Console.WriteLine($"Attempting to run '{command}' via system shell...");
            
            try
            {
                var startInfo = new ProcessStartInfo
                {
                    FileName = "/bin/sh",
                    Arguments = $"-c \"{command} {string.Join(" ", args ?? Array.Empty<string>())}\"",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };
                
                using var process = Process.Start(startInfo);
                if (process != null)
                {
                    // Stream output in real-time
                    var outputTask = process.StandardOutput.ReadToEndAsync();
                    var errorTask = process.StandardError.ReadToEndAsync();
                    
                    await process.WaitForExitAsync();
                    
                    var output = await outputTask;
                    var error = await errorTask;
                    
                    if (!string.IsNullOrEmpty(output))
                        Console.Write(output);
                    if (!string.IsNullOrEmpty(error))
                        Console.Error.Write(error);
                    
                    return process.ExitCode;
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Failed to execute '{command}': {ex.Message}");
                return 1;
            }
            
            Console.Error.WriteLine($"Command '{command}' not found");
            return 127;
        });
        
        app.RunAsync().GetAwaiter().GetResult();
    }
}