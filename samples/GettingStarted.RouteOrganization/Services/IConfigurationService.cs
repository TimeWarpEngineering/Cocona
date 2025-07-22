namespace GettingStarted.RouteOrganization.Services;

/// <summary>
/// Example service interface to demonstrate DI integration with static command handlers.
/// </summary>
public interface IConfigurationService
{
    string GetSetting(string key);
    void SetSetting(string key, string value);
    void ListSettings();
}