using Cocona.Command.Dispatcher;
using Cocona.Command.Dispatcher.Middlewares;
using System.Threading.Tasks;

namespace TimeWarp.Cocona.Routing.Middleware;

/// <summary>
/// Middleware that intercepts command execution for Mediator-based commands.
/// </summary>
public class CommandExecutionMiddleware : CommandDispatcherMiddleware
{
    private readonly IServiceProvider _serviceProvider;
    
    public CommandExecutionMiddleware(CommandDispatchDelegate next, IServiceProvider serviceProvider) 
        : base(next)
    {
        _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
    }
    
    public override async ValueTask<int> DispatchAsync(CommandDispatchContext ctx)
    {
        // Check if this is a command-based route by looking for CommandType in metadata
        var commandType = ctx.Command.Metadata.OfType<Type>().FirstOrDefault();
        
        if (commandType != null && commandType.GetInterfaces().Any(i => 
            i.IsGenericType && i.GetGenericTypeDefinition() == typeof(TimeWarp.Mediator.IRequest<>) ||
            i == typeof(TimeWarp.Mediator.IRequest)))
        {
            // This is a Mediator command - handle it specially
            var extractedValues = new Dictionary<string, string>();
            
            // Build extracted values from parsed command line
            foreach (var option in ctx.ParsedCommandLine.Options)
            {
                extractedValues[option.Option.Name] = option.Value ?? string.Empty;
            }
            
            foreach (var arg in ctx.ParsedCommandLine.Arguments)
            {
                // Find the corresponding argument descriptor by position
                var argDescriptor = ctx.Command.Arguments.FirstOrDefault(a => a.Order == arg.Position);
                if (argDescriptor != null)
                {
                    extractedValues[argDescriptor.Name] = arg.Value ?? string.Empty;
                }
            }
            
            
            try
            {
                // Get CommandExecutor from the service provider
                var commandExecutor = _serviceProvider.GetRequiredService<CommandExecutor>();
                
                // Execute through CommandExecutor
                var result = await commandExecutor.ExecuteCommandAsync(
                    commandType, 
                    extractedValues, 
                    ctx.CancellationToken);
                
                // Display the result
                CommandExecutor.DisplayResponse(result);
                
                return 0; // Success
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error executing command: {ex.Message}");
                return 1; // Error
            }
        }
        
        // Not a command route - continue with normal execution
        return await Next(ctx);
    }
}