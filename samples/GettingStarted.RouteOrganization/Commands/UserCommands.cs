namespace GettingStarted.RouteOrganization.Commands;

/// <summary>
/// Static class organizing all user-related command handlers.
/// Demonstrates how to organize commands by domain/feature area.
/// </summary>
public static class UserCommands
{
    // Simulated user data
    private static readonly Dictionary<int, (string Name, string Email, bool IsActive)> Users = new()
    {
        [1] = ("Alice Johnson", "alice@example.com", true),
        [2] = ("Bob Smith", "bob@example.com", true),
        [3] = ("Charlie Brown", "charlie@example.com", false),
    };
    
    public static void Get(int id)
    {
        
        if (Users.TryGetValue(id, out var user))
        {
            Console.WriteLine($"User #{id}:");
            Console.WriteLine($"  Name: {user.Name}");
            Console.WriteLine($"  Email: {user.Email}");
            Console.WriteLine($"  Status: {(user.IsActive ? "Active" : "Inactive")}");
        }
        else
        {
            Console.WriteLine($"User with ID {id} not found.");
        }
    }
    
    public static void List(bool activeOnly)
    {
        
        Console.WriteLine("Users:");
        foreach (var (id, user) in Users)
        {
            if (!activeOnly || user.IsActive)
            {
                Console.WriteLine($"  #{id}: {user.Name} ({user.Email}) - {(user.IsActive ? "Active" : "Inactive")}");
            }
        }
    }
    
    public static void Create(string name, string email)
    {
        
        var newId = Users.Count > 0 ? Users.Keys.Max() + 1 : 1;
        Users[newId] = (name, email, true);
        
        Console.WriteLine($"User created successfully with ID: {newId}");
    }
    
    public static void Deactivate(int id)
    {
        
        if (Users.TryGetValue(id, out var user))
        {
            Users[id] = (user.Name, user.Email, false);
            Console.WriteLine($"User {user.Name} has been deactivated.");
        }
        else
        {
            Console.WriteLine($"User with ID {id} not found.");
        }
    }
}