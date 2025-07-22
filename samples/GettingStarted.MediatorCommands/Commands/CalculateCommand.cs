using TimeWarp.Mediator;

namespace GettingStarted.MediatorCommands.Commands;

/// <summary>
/// Command for performing calculations.
/// Shows how route parameters map to command properties.
/// </summary>
public class CalculateCommand : IRequest<CalculateResponse>
{
    public double Value1 { get; set; }
    public double Value2 { get; set; }
    public string Operation { get; set; } = "add";
}

public class CalculateResponse
{
    public double Result { get; set; }
    public string Formula { get; set; } = string.Empty;
}