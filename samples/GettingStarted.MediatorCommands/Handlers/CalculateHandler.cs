using GettingStarted.MediatorCommands.Commands;
using TimeWarp.Mediator;

namespace GettingStarted.MediatorCommands.Handlers;

/// <summary>
/// Handler for CalculateCommand.
/// </summary>
public class CalculateHandler : IRequestHandler<CalculateCommand, CalculateResponse>
{
    public Task<CalculateResponse> Handle(CalculateCommand request, CancellationToken cancellationToken)
    {
        double result;
        string formula;
        
        switch (request.Operation.ToLower())
        {
            case "add":
                result = request.Value1 + request.Value2;
                formula = $"{request.Value1} + {request.Value2} = {result}";
                break;
                
            case "subtract":
                result = request.Value1 - request.Value2;
                formula = $"{request.Value1} - {request.Value2} = {result}";
                break;
                
            case "multiply":
                result = request.Value1 * request.Value2;
                formula = $"{request.Value1} × {request.Value2} = {result}";
                break;
                
            case "divide":
                if (request.Value2 == 0)
                    throw new InvalidOperationException("Cannot divide by zero");
                result = request.Value1 / request.Value2;
                formula = $"{request.Value1} ÷ {request.Value2} = {result:F2}";
                break;
                
            default:
                throw new InvalidOperationException($"Unknown operation: {request.Operation}");
        }
        
        return Task.FromResult(new CalculateResponse
        {
            Result = result,
            Formula = formula
        });
    }
}