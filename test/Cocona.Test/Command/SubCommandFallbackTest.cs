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
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Cocona.Test.Command
{
    /// <summary>
    /// Tests for FallbackCommand behavior with sub-commands.
    /// Sub-command fallback is now fully supported for both discovery and execution.
    /// </summary>
    public class SubCommandFallbackTest
    {
        private ServiceCollection CreateDefaultServices<TCommand>(string[] args)
        {
            var services = new ServiceCollection();
            services.AddSingleton<ICoconaParameterValidatorProvider, DataAnnotationsParameterValidatorProvider>();
            services.AddSingleton<ICoconaCommandProvider>(serviceProvider => new CoconaCommandProvider(new Type[] { typeof(TCommand) }));
            services.AddSingleton<ICoconaCommandLineArgumentProvider>(serviceProvider => new CoconaCommandLineArgumentProvider(args));
            services.AddTransient<ICoconaParameterBinder, CoconaParameterBinder>();
            services.AddTransient<ICoconaValueConverter, CoconaValueConverter>();
            services.AddTransient<ICoconaCommandLineParser, CoconaCommandLineParser>();
            services.AddTransient<ICoconaCommandDispatcher, CoconaCommandDispatcher>();
            services.AddTransient<ICoconaCommandResolver, CoconaCommandResolver>();
            services.AddTransient<ICoconaCommandMatcher, CoconaCommandMatcher>();
            services.AddTransient<ICoconaConsoleProvider>(sp => new NullConsoleProvider());
            services.AddSingleton<ICoconaAppContextAccessor, CoconaAppContextAccessor>();
            services.AddSingleton<ILoggerFactory, LoggerFactory>();
            services.AddSingleton<ICoconaInstanceActivator, CoconaInstanceActivator>();
            services.AddSingleton<ICoconaServiceProviderScopeSupport, CoconaServiceProviderScopeSupport>();
            services.AddSingleton<ICoconaCommandDispatcherPipelineBuilder>(
                serviceProvider =>
                {
                    var builder = new CoconaCommandDispatcherPipelineBuilder(serviceProvider, serviceProvider.GetService<ICoconaInstanceActivator>());
                    builder.UseMiddleware<CoconaCommandInvokeMiddleware>();
                    return builder;
                });

            return services;
        }

        class NullConsoleProvider : ICoconaConsoleProvider
        {
            public System.IO.TextWriter Output => System.IO.TextWriter.Null;
            public System.IO.TextWriter Error => System.IO.TextWriter.Null;
        }

        [Fact]
        public void SubCommand_With_Fallback_Should_Be_Discovered()
        {
            // This test PASSES! Sub-command fallback IS discovered correctly.
            // Arrange
            var commandProvider = new CoconaCommandProvider(new Type[] { typeof(RootCommandWithSubCommands) });
            
            // Act
            var commands = commandProvider.GetCommandCollection();
            
            // Assert
            Assert.NotNull(commands);
            var repoCommand = commands.All.FirstOrDefault(c => c.Name == "repo");
            Assert.NotNull(repoCommand);
            Assert.NotNull(repoCommand.SubCommands);
            
            // Check if sub-command has fallback - THIS WORKS!
            var subCommandFallback = repoCommand.SubCommands.Fallback;
            Assert.NotNull(subCommandFallback);
            Assert.Equal("RepoFallback", subCommandFallback.Method.Name);
        }

        [Fact]
        public async Task SubCommand_Fallback_Should_Execute()
        {
            // This test should now pass with our implementation of sub-command fallback execution
            
            // Arrange
            SubCommandsWithFallback.Reset();
            var services = CreateDefaultServices<RootCommandWithSubCommands>(new[] { "repo", "unknown-repo-command", "arg1" });
            var serviceProvider = services.BuildServiceProvider();
            var commandResolver = serviceProvider.GetRequiredService<ICoconaCommandResolver>();
            var dispatcher = serviceProvider.GetRequiredService<ICoconaCommandDispatcher>();
            var commands = serviceProvider.GetRequiredService<ICoconaCommandProvider>().GetCommandCollection();
            
            // Act & Assert
            var result = commandResolver.ParseAndResolve(commands, new[] { "repo", "unknown-repo-command", "arg1" });
            
            // This currently throws CommandNotFoundException
            await dispatcher.DispatchAsync(result);
            
            Assert.Equal("unknown-repo-command", SubCommandsWithFallback.LastFallbackCommand);
            Assert.Equal(new[] { "arg1" }, SubCommandsWithFallback.LastFallbackArgs);
        }

        [HasSubCommands(typeof(SubCommandsWithFallback), "repo", Description = "Repository commands")]
        public class RootCommandWithSubCommands
        {
            [Command("status")]
            public void Status()
            {
                Console.WriteLine("Root status");
            }
        }

        public class SubCommandsWithFallback
        {
            public static string LastFallbackCommand { get; private set; }
            public static string[] LastFallbackArgs { get; private set; }

            public static void Reset()
            {
                LastFallbackCommand = null;
                LastFallbackArgs = null;
            }

            [Command("list")]
            public void List()
            {
                Console.WriteLine("Listing repos");
            }

            [Command("add")]
            public void Add(string url)
            {
                Console.WriteLine($"Adding repo: {url}");
            }

            // This fallback should handle unknown repo sub-commands
            [FallbackCommand]
            public void RepoFallback([Argument] string command, [Argument] string[] args)
            {
                LastFallbackCommand = command;
                LastFallbackArgs = args ?? Array.Empty<string>();
                Console.WriteLine($"Unknown repo command: {command}");
            }
        }
    }
}