namespace GettingStarted.RouteOrganization.Services;

/// <summary>
/// Mock repository implementation for demonstration.
/// </summary>
public class Repository : IRepository
{
    private string _currentBranch = "main";
    private readonly List<string> _commits = new()
    {
        "1a2b3c4 Initial commit",
        "5d6e7f8 Add user authentication",
        "9g0h1i2 Fix bug in validation",
        "3k4l5m6 Update documentation",
        "7n8o9p0 Refactor data layer"
    };
    
    public string GetCurrentBranch() => _currentBranch;
    
    public void CreateBranch(string name)
    {
        _currentBranch = name;
    }
    
    public void Commit(string message)
    {
        var hash = Guid.NewGuid().ToString().Substring(0, 7);
        _commits.Insert(0, $"{hash} {message}");
    }
    
    public string[] GetRecentCommits(int count)
    {
        return _commits.Take(count).ToArray();
    }
}