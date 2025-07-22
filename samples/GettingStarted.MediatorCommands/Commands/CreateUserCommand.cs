using TimeWarp.Mediator;

namespace GettingStarted.MediatorCommands.Commands;

/// <summary>
/// Command for creating a new user.
/// Properties map to route parameters.
/// </summary>
public class CreateUserCommand : IRequest<CreateUserResponse>
{
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public int Age { get; set; }
}

public class CreateUserResponse
{
    public int UserId { get; set; }
    public string Message { get; set; } = string.Empty;
    
    public override string ToString()
    {
        return $"✓ User created successfully!\n  ID: {UserId}\n  {Message}";
    }
}