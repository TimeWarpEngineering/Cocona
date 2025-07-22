using FluentValidation;
using GettingStarted.MediatorCommands.Commands;
using TimeWarp.Mediator;

namespace GettingStarted.MediatorCommands.Handlers;

/// <summary>
/// Handler for CreateUserCommand.
/// </summary>
public class CreateUserHandler : IRequestHandler<CreateUserCommand, CreateUserResponse>
{
    private readonly IValidator<CreateUserCommand> _validator;
    private static int _nextUserId = 1000;
    
    public CreateUserHandler(IValidator<CreateUserCommand> validator)
    {
        _validator = validator;
    }
    
    public async Task<CreateUserResponse> Handle(CreateUserCommand request, CancellationToken cancellationToken)
    {
        // Validate the command
        var validationResult = await _validator.ValidateAsync(request, cancellationToken);
        if (!validationResult.IsValid)
        {
            var errors = string.Join("\n", validationResult.Errors.Select(e => $"  - {e.ErrorMessage}"));
            throw new ValidationException($"Validation failed:\n{errors}");
        }
        
        // Simulate user creation
        await Task.Delay(100, cancellationToken); // Simulate database operation
        
        var userId = _nextUserId++;
        
        return new CreateUserResponse
        {
            UserId = userId,
            Message = $"User '{request.Name}' created with email {request.Email}"
        };
    }
}