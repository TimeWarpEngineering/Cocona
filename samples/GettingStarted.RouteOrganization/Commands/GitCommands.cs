using GettingStarted.RouteOrganization.Services;

namespace GettingStarted.RouteOrganization.Commands;

/// <summary>
/// Static class organizing all git-related command handlers.
/// Each method is a self-contained command handler that can receive DI services.
/// </summary>
public static class GitCommands
{
    public static void Status(IRepository repo)
    {
        var branch = repo.GetCurrentBranch();
        Console.WriteLine($"On branch {branch}");
        Console.WriteLine($"Your branch is up to date with 'origin/{branch}'.");
        Console.WriteLine();
        Console.WriteLine("nothing to commit, working tree clean");
    }
    
    public static void Commit(string message, IRepository repo)
    {
        repo.Commit(message);
        var branch = repo.GetCurrentBranch();
        Console.WriteLine($"[{branch} 1a2b3c4] {message}");
        Console.WriteLine(" 1 file changed, 10 insertions(+)");
    }
    
    public static void Branch(string name, IRepository repo)
    {
        repo.CreateBranch(name);
        Console.WriteLine($"Switched to a new branch '{name}'");
    }
    
    public static void Push(string remote, string branch)
    {
        Console.WriteLine($"Pushing to {remote}/{branch}...");
        Console.WriteLine("Everything up-to-date");
    }
    
    public static void Log(int count, IRepository repo)
    {
        Console.WriteLine($"Showing last {count} commits:");
        var commits = repo.GetRecentCommits(count);
        foreach (var commit in commits)
        {
            Console.WriteLine(commit);
        }
    }
}