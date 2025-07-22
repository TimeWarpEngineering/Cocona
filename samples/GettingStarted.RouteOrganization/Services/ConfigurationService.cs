using Microsoft.Extensions.Logging;

namespace GettingStarted.RouteOrganization.Services;

/// <summary>
/// Example service implementation showing how services can be injected into static command handlers.
/// </summary>
public class ConfigurationService : IConfigurationService
{
    private readonly Dictionary<string, string> _settings = new();
    private readonly ILogger<ConfigurationService> _logger;
    
    public ConfigurationService(ILogger<ConfigurationService> logger)
    {
        _logger = logger;
        
        // Initialize with some default settings
        _settings["api.url"] = "https://api.example.com";
        _settings["api.timeout"] = "30";
        _settings["app.theme"] = "dark";
        _settings["app.language"] = "en-US";
    }
    
    public string GetSetting(string key)
    {
        _logger.LogInformation("Getting setting: {Key}", key);
        return _settings.TryGetValue(key, out var value) ? value : "Not found";
    }
    
    public void SetSetting(string key, string value)
    {
        _logger.LogInformation("Setting {Key} = {Value}", key, value);
        _settings[key] = value;
    }
    
    public void ListSettings()
    {
        _logger.LogInformation("Listing all settings");
        Console.WriteLine("Current settings:");
        foreach (var (key, value) in _settings.OrderBy(x => x.Key))
        {
            Console.WriteLine($"  {key} = {value}");
        }
    }
}