namespace GettingStarted.RouteOrganization.Services;

/// <summary>
/// Example repository service to demonstrate DI with git commands.
/// </summary>
public interface IRepository
{
    string GetCurrentBranch();
    void CreateBranch(string name);
    void Commit(string message);
    string[] GetRecentCommits(int count);
}