using Cocona.Command.Dispatcher;
using Cocona.CommandLine;

namespace Cocona.Command;

public class CoconaCommandResolver : ICoconaCommandResolver
{
    private readonly ICoconaCommandLineParser _commandLineParser;
    private readonly ICoconaCommandMatcher _commandMatcher;

    public CoconaCommandResolver(
        ICoconaCommandLineParser commandLineParser,
        ICoconaCommandMatcher commandMatcher
    )
    {
        _commandLineParser = commandLineParser;
        _commandMatcher = commandMatcher;
    }

    public CommandResolverResult ParseAndResolve(CommandCollection commandCollection, IReadOnlyList<string> args)
    {
        var subCommandStack = new List<CommandDescriptor>();

        Retry:
        
        // Check if fallback command wants to override help before any command resolution
        // Only intercept if help is requested without a specific command or for a non-existent command
        if (commandCollection.Fallback != null && args.Any(a => a == "--help" || a == "-h"))
        {
            var fallbackAttrs = commandCollection.Fallback.Metadata.OfType<FallbackCommandAttribute>().FirstOrDefault();
            if (fallbackAttrs?.OverrideBuiltInHelp == true)
            {
                // Check if this is root-level help (no command specified) or help for unknown command
                bool isRootHelp = args.Count == 1 && (args[0] == "--help" || args[0] == "-h");
                bool hasCommandBeforeHelp = false;
                
                if (!isRootHelp && args.Count > 1)
                {
                    // Check if the first argument is a valid command
                    var firstArg = args[0];
                    if (!_commandMatcher.TryGetCommand(firstArg, commandCollection, out _))
                    {
                        // Unknown command with help - intercept it
                        hasCommandBeforeHelp = true;
                    }
                }
                
                if (isRootHelp || hasCommandBeforeHelp)
                {
                    // Route directly to fallback command with "help" as the command
                    var helpArgs = new List<string> { "help" };
                    helpArgs.AddRange(args.Where(a => a != "--help" && a != "-h"));
                    
                    var fallbackParsedCommandLine = _commandLineParser.ParseCommand(
                        helpArgs, 
                        Array.Empty<ICommandOptionDescriptor>(), 
                        commandCollection.Fallback.Arguments);
                        
                    return new CommandResolverResult(true, commandCollection, fallbackParsedCommandLine, commandCollection.Fallback, subCommandStack);
                }
            }
        }
        
        var matchedCommand = default(CommandDescriptor);
        if (commandCollection.All.Count == 1 && (commandCollection.All[0].Flags.HasFlag(CommandFlags.Primary) && !commandCollection.All[0].Flags.HasFlag(CommandFlags.SubCommandsEntryPoint)))
        {
            // single-command style (unnamed command)
            matchedCommand = commandCollection.All[0];
        }
        else if (commandCollection.All.Count > 0)
        {
            // multi-commands hosted style
            if (_commandLineParser.TryGetCommandName(args, out var commandName))
            {
                if (!_commandMatcher.TryGetCommand(commandName, commandCollection, out matchedCommand))
                {
                    // Instead of throwing, return an unsuccessful result with the parsed command line
                    // This allows the dispatcher to check for a fallback command
                    var unparsedCommandLine = new ParsedCommandLine(
                        Array.Empty<CommandOption>(),
                        Array.Empty<CommandArgument>(),
                        args.ToArray() // Pass all args as unknown/unparsed
                    );
                    return new CommandResolverResult(false, commandCollection, unparsedCommandLine, null, subCommandStack);
                }

                // NOTE: Skip a first argument that is command name.
                args = args.Skip(1).ToArray();

                // If the command has nested sub-commands, try to restart parse command.
                if (matchedCommand.SubCommands != null)
                {
                    commandCollection = matchedCommand.SubCommands;
                    subCommandStack.Add(matchedCommand);
                    goto Retry;
                }
            }
            else
            {
                // Use default command (NOTE: The default command must have no argument.)
                matchedCommand = commandCollection.Primary ?? throw new CommandNotFoundException("", commandCollection, "A primary command was not found.");
            }
        }

        // Found a command and dispatch.
        if (matchedCommand != null)
        {
            // resolve command overload
            if (matchedCommand.Overloads.Any())
            {
                // Try parse command-line for overload resolution by options.
                var preParsedCommandLine = _commandLineParser.ParseCommand(args, matchedCommand.Options.OfType<ICommandOptionDescriptor>().Concat(matchedCommand.OptionLikeCommands).ToArray(), matchedCommand.Arguments);
                matchedCommand = _commandMatcher.ResolveOverload(matchedCommand, preParsedCommandLine);
            }

            var parsedCommandLine = _commandLineParser.ParseCommand(args, matchedCommand.Options.OfType<ICommandOptionDescriptor>().Concat(matchedCommand.OptionLikeCommands).ToArray(), matchedCommand.Arguments);

            // OptionLikeCommand
            if (parsedCommandLine.Options.FirstOrDefault(x => x.Option is CommandOptionLikeCommandDescriptor) is var commandOption &&
                commandOption.Option is CommandOptionLikeCommandDescriptor optionLikeCommand)
            {
                subCommandStack.Add(matchedCommand);
                matchedCommand = optionLikeCommand.Command;
                parsedCommandLine = _commandLineParser.ParseCommand(args.Skip(commandOption.Position + 1).ToArray(), matchedCommand.Options, matchedCommand.Arguments);
            }

            return new CommandResolverResult(true, commandCollection, parsedCommandLine, matchedCommand, subCommandStack);
        }

        // No command matched - check if there's a fallback command
        if (commandCollection.Fallback != null && args.Count > 0)
        {
            // Parse the command line as if all arguments are for the fallback
            // The first argument is the attempted command name
            var fallbackParsedCommandLine = _commandLineParser.ParseCommand(args, Array.Empty<ICommandOptionDescriptor>(), commandCollection.Fallback.Arguments);
            return new CommandResolverResult(false, commandCollection, fallbackParsedCommandLine, null, subCommandStack);
        }

        return new CommandResolverResult(false, commandCollection, null, null, null);
    }
}