using GettingStarted.RouteOrganization.Services;

namespace GettingStarted.RouteOrganization.Commands;

/// <summary>
/// Static class for configuration-related commands.
/// Demonstrates how static handlers can receive injected services.
/// </summary>
public static class ConfigCommands
{
    public static void Get(string key, IConfigurationService configService)
    {
        var value = configService.GetSetting(key);
        Console.WriteLine($"{key} = {value}");
    }
    
    public static void Set(string key, string value, IConfigurationService configService)
    {
        configService.SetSetting(key, value);
        Console.WriteLine($"Configuration updated: {key} = {value}");
    }
    
    public static void List(IConfigurationService configService)
    {
        configService.ListSettings();
    }
    
    public static void Reset(IConfigurationService configService)
    {
        
        // Reset to defaults
        configService.SetSetting("api.url", "https://api.example.com");
        configService.SetSetting("api.timeout", "30");
        configService.SetSetting("app.theme", "dark");
        configService.SetSetting("app.language", "en-US");
        
        Console.WriteLine("Configuration reset to defaults.");
    }
}