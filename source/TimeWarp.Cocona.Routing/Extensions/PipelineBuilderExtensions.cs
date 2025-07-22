using Cocona.Command.Dispatcher;
using TimeWarp.Cocona.Routing.Middleware;

namespace TimeWarp.Cocona.Routing.Extensions;

/// <summary>
/// Extension methods for configuring the command dispatcher pipeline.
/// </summary>
public static class PipelineBuilderExtensions
{
    /// <summary>
    /// Adds command execution middleware to support Mediator-based commands.
    /// </summary>
    public static ICoconaCommandDispatcherPipelineBuilder UseCommandExecution(this ICoconaCommandDispatcherPipelineBuilder builder)
    {
        return builder.UseMiddleware<CommandExecutionMiddleware>();
    }
}