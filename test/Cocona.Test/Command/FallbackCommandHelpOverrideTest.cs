using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Cocona.Application;
using Cocona.Command;
using Cocona.Command.Binder;
using Cocona.Command.Binder.Validation;
using Cocona.Command.Dispatcher;
using Cocona.Command.Dispatcher.Middlewares;
using Cocona.CommandLine;
using Cocona.Hosting;
using Cocona.Localization.Internal;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Cocona.Test.Command
{
    /// <summary>
    /// Tests for FallbackCommand help override functionality.
    /// </summary>
    public class FallbackCommandHelpOverrideTest
    {
        private ServiceCollection CreateDefaultServices<TCommand>(string[] args)
        {
            var services = new ServiceCollection();
            services.AddSingleton<ICoconaParameterValidatorProvider, DataAnnotationsParameterValidatorProvider>();
            services.AddSingleton<ICoconaCommandProvider>(serviceProvider => 
            {
                var baseProvider = new CoconaCommandProvider(new Type[] { typeof(TCommand) });
                return new Cocona.Command.BuiltIn.CoconaBuiltInCommandProvider(baseProvider, enableShellCompletionSupport: false);
            });
            services.AddSingleton<ICoconaCommandLineArgumentProvider>(serviceProvider => new CoconaCommandLineArgumentProvider(args));
            services.AddTransient<ICoconaParameterBinder, CoconaParameterBinder>();
            services.AddTransient<ICoconaValueConverter, CoconaValueConverter>();
            services.AddTransient<ICoconaCommandLineParser, CoconaCommandLineParser>();
            services.AddTransient<ICoconaCommandDispatcher, CoconaCommandDispatcher>();
            services.AddTransient<ICoconaCommandResolver, CoconaCommandResolver>();
            services.AddTransient<ICoconaCommandMatcher, CoconaCommandMatcher>();
            services.AddTransient<ICoconaConsoleProvider, TestConsoleProvider>();
            services.AddSingleton<ICoconaAppContextAccessor, CoconaAppContextAccessor>();
            services.AddSingleton<ILoggerFactory, LoggerFactory>();
            services.AddSingleton<ICoconaInstanceActivator, CoconaInstanceActivator>();
            services.AddSingleton<ICoconaServiceProviderScopeSupport, CoconaServiceProviderScopeSupport>();
            services.AddSingleton<ICoconaCommandDispatcherPipelineBuilder>(
                serviceProvider =>
                {
                    var builder = new CoconaCommandDispatcherPipelineBuilder(serviceProvider, serviceProvider.GetService<ICoconaInstanceActivator>());
                    builder.UseMiddleware<HandleParameterBindExceptionMiddleware>();
                    builder.UseMiddleware<HandleExceptionAndExitMiddleware>();
                    builder.UseMiddleware<CoconaCommandInvokeMiddleware>();
                    return builder;
                });

            // Add built-in command support
            services.AddTransient<Cocona.Help.ICoconaCommandHelpProvider, Cocona.Help.CoconaCommandHelpProvider>();
            services.AddTransient<Cocona.Help.ICoconaHelpMessageBuilder, Cocona.Help.CoconaHelpMessageBuilder>();
            services.AddTransient<Cocona.Help.ICoconaHelpRenderer, Cocona.Help.CoconaHelpRenderer>();
            services.AddTransient<Cocona.Application.ICoconaApplicationMetadataProvider, Cocona.Application.CoconaApplicationMetadataProvider>();
            services.AddTransient<Cocona.Localization.ICoconaLocalizer, NullCoconaLocalizer>();

            return services;
        }

        class TestConsoleProvider : ICoconaConsoleProvider
        {
            public StringWriter StandardOutput { get; } = new StringWriter();
            public StringWriter StandardError { get; } = new StringWriter();
            
            public TextWriter Output => StandardOutput;
            public TextWriter Error => StandardError;
        }

        class NullCoconaLocalizer : Cocona.Localization.ICoconaLocalizer
        {
            public string GetCommandDescription(CommandDescriptor command) => command.Description;
            public string GetOptionDescription(CommandDescriptor command, ICommandOptionDescriptor option) => option.Description;
            public string GetArgumentDescription(CommandDescriptor command, CommandArgumentDescriptor argument) => argument.Description;
        }

        [Fact]
        public async Task FallbackCommand_WithHelpOverride_InterceptsHelp()
        {
            // Arrange
            CommandWithHelpOverride.Reset();
            var args = new[] { "--help" };
            var services = CreateDefaultServices<CommandWithHelpOverride>(args);
            var serviceProvider = services.BuildServiceProvider();
            
            var commandResolver = serviceProvider.GetRequiredService<ICoconaCommandResolver>();
            var dispatcher = serviceProvider.GetRequiredService<ICoconaCommandDispatcher>();
            var commands = serviceProvider.GetRequiredService<ICoconaCommandProvider>().GetCommandCollection();
            
            // Act
            var result = commandResolver.ParseAndResolve(commands, args);
            await dispatcher.DispatchAsync(result);
            
            // Assert
            Assert.True(CommandWithHelpOverride.HelpOverrideExecuted);
            Assert.Equal("help", CommandWithHelpOverride.LastCommand);
        }

        [Fact]
        public async Task FallbackCommand_WithoutHelpOverride_UsesBuiltInHelp()
        {
            // Arrange
            CommandWithoutHelpOverride.Reset();
            var args = new[] { "--help" };
            var services = CreateDefaultServices<CommandWithoutHelpOverride>(args);
            var serviceProvider = services.BuildServiceProvider();
            
            var commandResolver = serviceProvider.GetRequiredService<ICoconaCommandResolver>();
            var dispatcher = serviceProvider.GetRequiredService<ICoconaCommandDispatcher>();
            var commands = serviceProvider.GetRequiredService<ICoconaCommandProvider>().GetCommandCollection();
            
            // Act
            var result = commandResolver.ParseAndResolve(commands, args);
            await dispatcher.DispatchAsync(result);
            
            // Assert
            // The important thing is that fallback was NOT executed (built-in help handled it)
            Assert.False(CommandWithoutHelpOverride.FallbackExecuted);
        }

        [Fact]
        public async Task FallbackCommand_WithHelpOverride_WorksWithShortHelp()
        {
            // Arrange
            CommandWithHelpOverride.Reset();
            var args = new[] { "-h" };
            var services = CreateDefaultServices<CommandWithHelpOverride>(args);
            var serviceProvider = services.BuildServiceProvider();
            
            var commandResolver = serviceProvider.GetRequiredService<ICoconaCommandResolver>();
            var dispatcher = serviceProvider.GetRequiredService<ICoconaCommandDispatcher>();
            var commands = serviceProvider.GetRequiredService<ICoconaCommandProvider>().GetCommandCollection();
            
            // Act
            var result = commandResolver.ParseAndResolve(commands, args);
            await dispatcher.DispatchAsync(result);
            
            // Assert
            Assert.True(CommandWithHelpOverride.HelpOverrideExecuted);
            Assert.Equal("help", CommandWithHelpOverride.LastCommand);
        }

        [Fact]
        public async Task FallbackCommand_WithHelpOverride_DoesNotInterceptKnownCommandHelp()
        {
            // Arrange
            CommandWithHelpOverride.Reset();
            var args = new[] { "status", "--help" };
            var services = CreateDefaultServices<CommandWithHelpOverride>(args);
            var serviceProvider = services.BuildServiceProvider();
            
            var commandResolver = serviceProvider.GetRequiredService<ICoconaCommandResolver>();
            var dispatcher = serviceProvider.GetRequiredService<ICoconaCommandDispatcher>();
            var commands = serviceProvider.GetRequiredService<ICoconaCommandProvider>().GetCommandCollection();
            
            // Act
            var result = commandResolver.ParseAndResolve(commands, args);
            await dispatcher.DispatchAsync(result);
            
            // Assert
            // The important thing is that help override was NOT executed for known commands
            Assert.False(CommandWithHelpOverride.HelpOverrideExecuted);
        }

        public class CommandWithHelpOverride
        {
            public static bool HelpOverrideExecuted { get; private set; }
            public static string LastCommand { get; private set; }
            
            public static void Reset()
            {
                HelpOverrideExecuted = false;
                LastCommand = null;
            }
            
            [Command("status")]
            public void Status()
            {
                Console.WriteLine("Status OK");
            }
            
            [FallbackCommand(OverrideBuiltInHelp = true)]
            public int HandleFallback([Argument] string command, [Argument] string[]? args)
            {
                LastCommand = command;
                
                if (command == "help")
                {
                    HelpOverrideExecuted = true;
                    Console.WriteLine("Custom unified help message");
                    return 0;
                }
                
                Console.WriteLine($"Unknown command: {command}");
                return 1;
            }
        }

        [Fact]
        public async Task FallbackCommand_WithHelpOverride_WorksWithSubCommands()
        {
            // Arrange
            CommandWithSubCommandsAndHelpOverride.Reset();
            var args = new[] { "repo", "--help" };
            var services = CreateDefaultServices<MainCommandWithSubCommands>(args);
            var serviceProvider = services.BuildServiceProvider();
            
            var commandResolver = serviceProvider.GetRequiredService<ICoconaCommandResolver>();
            var dispatcher = serviceProvider.GetRequiredService<ICoconaCommandDispatcher>();
            var commands = serviceProvider.GetRequiredService<ICoconaCommandProvider>().GetCommandCollection();
            
            // Act
            var result = commandResolver.ParseAndResolve(commands, args);
            await dispatcher.DispatchAsync(result);
            
            // Assert
            Assert.True(CommandWithSubCommandsAndHelpOverride.HelpOverrideExecuted);
            Assert.Equal("help", CommandWithSubCommandsAndHelpOverride.LastCommand);
        }
        
        [HasSubCommands(typeof(CommandWithSubCommandsAndHelpOverride), "repo", Description = "Repository commands")]
        public class MainCommandWithSubCommands
        {
            [Command("status")]
            public void Status() => Console.WriteLine("Main status");
        }
        
        public class CommandWithSubCommandsAndHelpOverride
        {
            public static bool HelpOverrideExecuted { get; private set; }
            public static string LastCommand { get; private set; }
            
            public static void Reset()
            {
                HelpOverrideExecuted = false;
                LastCommand = null;
            }
            
            [Command("list")]
            public void List() => Console.WriteLine("Listing repos");
            
            [FallbackCommand(OverrideBuiltInHelp = true)]
            public int HandleRepoFallback([Argument] string command, [Argument] string[]? args)
            {
                LastCommand = command;
                
                if (command == "help")
                {
                    HelpOverrideExecuted = true;
                    Console.WriteLine("Custom repo help");
                    return 0;
                }
                
                Console.WriteLine($"Unknown repo command: {command}");
                return 1;
            }
        }

        public class CommandWithoutHelpOverride
        {
            public static bool FallbackExecuted { get; private set; }
            
            public static void Reset()
            {
                FallbackExecuted = false;
            }
            
            [Command("status")]
            public void Status()
            {
                Console.WriteLine("Status OK");
            }
            
            [PrimaryCommand]
            public void Primary()
            {
                Console.WriteLine("Primary command");
            }
            
            [FallbackCommand] // OverrideBuiltInHelp defaults to false
            public int HandleFallback([Argument] string command, [Argument] string[]? args)
            {
                FallbackExecuted = true;
                Console.WriteLine($"Fallback: {command}");
                return 0;
            }
        }
    }
}