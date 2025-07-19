using System;
using System.Collections.Generic;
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
    public class FallbackCommandTest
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
            public TextWriter Output => TextWriter.Null;
            public TextWriter Error => TextWriter.Null;
        }

        [Fact]
        public void CommandCollection_Should_Have_Fallback_Property()
        {
            // Arrange
            var commands = new List<CommandDescriptor>();
            
            // Act
            var collection = new CommandCollection(commands);
            
            // Assert
            collection.Fallback.Should().BeNull();
        }

        [Fact]
        public void CommandCollection_Should_Set_Fallback_Command()
        {
            // Arrange
            var provider = new CoconaCommandProvider(
                new[]
                {
                    typeof(CommandTestFallback)
                }
            );
            
            // Act
            var commands = provider.GetCommandCollection();
            
            // Assert
            commands.Fallback.Should().NotBeNull();
            commands.Fallback.Name.Should().Be("FallbackHandler");
        }

        [Fact]
        public void CommandCollection_Should_Throw_If_Multiple_Fallback_Commands()
        {
            // Arrange & Act & Assert
            var ex = Assert.Throws<CoconaException>(() =>
            {
                var provider = new CoconaCommandProvider(
                    new[]
                    {
                        typeof(CommandTestMultipleFallback)
                    }
                );
                provider.GetCommandCollection();
            });
            
            ex.Message.Should().Contain("more than one fallback command");
        }

        [Fact]
        public void CommandDescriptor_IsFallbackCommand_Should_Be_True()
        {
            // Arrange
            var provider = new CoconaCommandProvider(
                new[]
                {
                    typeof(CommandTestFallback)
                }
            );
            
            // Act
            var commands = provider.GetCommandCollection();
            var fallbackCommand = commands.All.FirstOrDefault(c => c.IsFallbackCommand);
            
            // Assert
            fallbackCommand.Should().NotBeNull();
            fallbackCommand.IsFallbackCommand.Should().BeTrue();
            fallbackCommand.IsPrimaryCommand.Should().BeFalse();
        }

        [Fact]
        public void CommandFlags_Should_Include_Fallback()
        {
            // Arrange
            var provider = new CoconaCommandProvider(
                new[]
                {
                    typeof(CommandTestFallback)
                }
            );
            
            // Act
            var commands = provider.GetCommandCollection();
            var fallbackCommand = commands.All.FirstOrDefault(c => c.IsFallbackCommand);
            
            // Assert
            fallbackCommand.Should().NotBeNull();
            ((fallbackCommand.Flags & CommandFlags.Fallback) == CommandFlags.Fallback).Should().BeTrue();
        }

        [Fact]
        public async Task Dispatcher_Should_Use_Fallback_When_Command_Not_Found()
        {
            // Arrange
            var services = CreateDefaultServices<CommandTestFallback>(new[] { "unknown-command", "arg1", "arg2" });
            var serviceProvider = services.BuildServiceProvider();
            
            var dispatcher = serviceProvider.GetRequiredService<ICoconaCommandDispatcher>();
            var commandProvider = serviceProvider.GetRequiredService<ICoconaCommandProvider>();
            var commandResolver = serviceProvider.GetRequiredService<ICoconaCommandResolver>();
            var commands = commandProvider.GetCommandCollection();
            
            // Act
            var result = commandResolver.ParseAndResolve(commands, new[] { "unknown-command", "arg1", "arg2" });
            
            // Assert
            result.Success.Should().BeFalse();
            result.ParsedCommandLine.Should().NotBeNull();
            result.ParsedCommandLine.UnknownOptions.Count.Should().Be(3);
            result.ParsedCommandLine.UnknownOptions[0].Should().Be("unknown-command");
        }

        [Fact]
        public async Task Fallback_Command_Should_Receive_Command_And_Args()
        {
            // Arrange
            CommandTestFallback.Reset();
            var services = CreateDefaultServices<CommandTestFallback>(new[] { "unknown", "arg1", "arg2" });
            var serviceProvider = services.BuildServiceProvider();
            
            var dispatcher = serviceProvider.GetRequiredService<ICoconaCommandDispatcher>();
            var commandProvider = serviceProvider.GetRequiredService<ICoconaCommandProvider>();
            var commandResolver = serviceProvider.GetRequiredService<ICoconaCommandResolver>();
            var commands = commandProvider.GetCommandCollection();
            
            // Act
            var result = commandResolver.ParseAndResolve(commands, new[] { "unknown", "arg1", "arg2" });
            await dispatcher.DispatchAsync(result);
            
            // Assert
            CommandTestFallback.LastFallbackCommand.Should().Be("unknown");
            CommandTestFallback.LastFallbackArgs.Should().BeEquivalentTo(new[] { "arg1", "arg2" });
        }

        public class CommandTestFallback
        {
            public static string LastFallbackCommand { get; private set; }
            public static string[] LastFallbackArgs { get; private set; }

            public static void Reset()
            {
                LastFallbackCommand = null;
                LastFallbackArgs = null;
            }

            public void KnownCommand()
            {
                // Regular command
            }

            [FallbackCommand]
            public void FallbackHandler([Argument] string command, [Argument] string[] args)
            {
                LastFallbackCommand = command;
                LastFallbackArgs = args ?? Array.Empty<string>();
            }
        }

        [Fact]
        public async Task Async_Fallback_Command_Task_Should_Work()
        {
            // Arrange
            CommandTestAsyncFallback.Reset();
            var services = CreateDefaultServices<CommandTestAsyncFallback>(new[] { "unknown", "async1", "async2" });
            var serviceProvider = services.BuildServiceProvider();
            
            var dispatcher = serviceProvider.GetRequiredService<ICoconaCommandDispatcher>();
            var commandProvider = serviceProvider.GetRequiredService<ICoconaCommandProvider>();
            var commandResolver = serviceProvider.GetRequiredService<ICoconaCommandResolver>();
            var commands = commandProvider.GetCommandCollection();
            
            // Act
            var result = commandResolver.ParseAndResolve(commands, new[] { "unknown", "async1", "async2" });
            await dispatcher.DispatchAsync(result);
            
            // Assert
            CommandTestAsyncFallback.LastFallbackCommand.Should().Be("unknown");
            CommandTestAsyncFallback.LastFallbackArgs.Should().BeEquivalentTo(new[] { "async1", "async2" });
            CommandTestAsyncFallback.WasAsync.Should().BeTrue();
        }

        [Fact]
        public async Task Async_Fallback_Command_TaskInt_Should_Work()
        {
            // Arrange
            CommandTestAsyncFallbackTaskInt.Reset();
            var services = CreateDefaultServices<CommandTestAsyncFallbackTaskInt>(new[] { "unknown", "test" });
            var serviceProvider = services.BuildServiceProvider();
            
            var dispatcher = serviceProvider.GetRequiredService<ICoconaCommandDispatcher>();
            var commandProvider = serviceProvider.GetRequiredService<ICoconaCommandProvider>();
            var commandResolver = serviceProvider.GetRequiredService<ICoconaCommandResolver>();
            var commands = commandProvider.GetCommandCollection();
            
            // Act
            var result = commandResolver.ParseAndResolve(commands, new[] { "unknown", "test" });
            var exitCode = await dispatcher.DispatchAsync(result);
            
            // Assert
            exitCode.Should().Be(42);
            CommandTestAsyncFallbackTaskInt.LastFallbackCommand.Should().Be("unknown");
        }

        [Fact]
        public async Task Async_Fallback_Command_ValueTask_Should_Work()
        {
            // Arrange
            CommandTestAsyncFallbackValueTask.Reset();
            var services = CreateDefaultServices<CommandTestAsyncFallbackValueTask>(new[] { "unknown-value-task" });
            var serviceProvider = services.BuildServiceProvider();
            
            var dispatcher = serviceProvider.GetRequiredService<ICoconaCommandDispatcher>();
            var commandProvider = serviceProvider.GetRequiredService<ICoconaCommandProvider>();
            var commandResolver = serviceProvider.GetRequiredService<ICoconaCommandResolver>();
            var commands = commandProvider.GetCommandCollection();
            
            // Act
            var result = commandResolver.ParseAndResolve(commands, new[] { "unknown-value-task" });
            await dispatcher.DispatchAsync(result);
            
            // Assert
            CommandTestAsyncFallbackValueTask.LastFallbackCommand.Should().Be("unknown-value-task");
            CommandTestAsyncFallbackValueTask.WasAsync.Should().BeTrue();
        }

        public class CommandTestMultipleFallback
        {
            [FallbackCommand]
            public void FallbackHandler1(string command, string[] args)
            {
            }

            [FallbackCommand]
            public void FallbackHandler2(string command, string[] args)
            {
            }
        }

        public class CommandTestAsyncFallback
        {
            public static string LastFallbackCommand { get; private set; }
            public static string[] LastFallbackArgs { get; private set; }
            public static bool WasAsync { get; private set; }

            public static void Reset()
            {
                LastFallbackCommand = null;
                LastFallbackArgs = null;
                WasAsync = false;
            }

            public void KnownCommand()
            {
                // Regular command
            }

            [FallbackCommand]
            public async Task FallbackHandler([Argument] string command, [Argument] string[] args)
            {
                await Task.Delay(10); // Simulate async work
                LastFallbackCommand = command;
                LastFallbackArgs = args ?? Array.Empty<string>();
                WasAsync = true;
            }
        }

        public class CommandTestAsyncFallbackTaskInt
        {
            public static string LastFallbackCommand { get; private set; }

            public static void Reset()
            {
                LastFallbackCommand = null;
            }

            [FallbackCommand]
            public async Task<int> FallbackHandler([Argument] string command, [Argument] string[] args)
            {
                await Task.Delay(10); // Simulate async work
                LastFallbackCommand = command;
                return 42; // Custom exit code
            }
        }

        public class CommandTestAsyncFallbackValueTask
        {
            public static string LastFallbackCommand { get; private set; }
            public static bool WasAsync { get; private set; }

            public static void Reset()
            {
                LastFallbackCommand = null;
                WasAsync = false;
            }

            [FallbackCommand]
            public async ValueTask FallbackHandler([Argument] string command, [Argument] string[]? args = null)
            {
                await Task.Delay(10); // Simulate async work
                LastFallbackCommand = command;
                WasAsync = true;
            }
        }

        [Fact]
        public void Static_Fallback_Command_Should_Be_Discovered()
        {
            // Arrange
            var commandProvider = new CoconaCommandProvider(new Type[] { typeof(CommandTestStaticFallback) });
            
            // Act
            var commands = commandProvider.GetCommandCollection();
            
            // Assert
            Assert.NotNull(commands.Fallback);
            Assert.True(commands.Fallback.Method.IsStatic);
            Assert.Equal("StaticFallbackHandler", commands.Fallback.Method.Name);
        }

        [Fact]
        public async Task Static_Fallback_Command_Should_Execute()
        {
            // Arrange
            CommandTestStaticFallback.Reset();
            var services = CreateDefaultServices<CommandTestStaticFallback>(new[] { "unknown-static", "arg1", "arg2" });
            var serviceProvider = services.BuildServiceProvider();
            var commandResolver = serviceProvider.GetRequiredService<ICoconaCommandResolver>();
            var dispatcher = serviceProvider.GetRequiredService<ICoconaCommandDispatcher>();
            var commands = serviceProvider.GetRequiredService<ICoconaCommandProvider>().GetCommandCollection();
            
            // Act
            var result = commandResolver.ParseAndResolve(commands, new[] { "unknown-static", "arg1", "arg2" });
            await dispatcher.DispatchAsync(result);
            
            // Assert
            Assert.Equal("unknown-static", CommandTestStaticFallback.LastFallbackCommand);
            Assert.Equal(new[] { "arg1", "arg2" }, CommandTestStaticFallback.LastFallbackArgs);
        }

        [Fact]
        public async Task Static_Async_Fallback_Command_Should_Work()
        {
            // Arrange
            CommandTestStaticAsyncFallback.Reset();
            var services = CreateDefaultServices<CommandTestStaticAsyncFallback>(new[] { "async-unknown", "test" });
            var serviceProvider = services.BuildServiceProvider();
            var commandResolver = serviceProvider.GetRequiredService<ICoconaCommandResolver>();
            var dispatcher = serviceProvider.GetRequiredService<ICoconaCommandDispatcher>();
            var commands = serviceProvider.GetRequiredService<ICoconaCommandProvider>().GetCommandCollection();
            
            // Act
            var result = commandResolver.ParseAndResolve(commands, new[] { "async-unknown", "test" });
            var exitCode = await dispatcher.DispatchAsync(result);
            
            // Assert
            Assert.Equal(99, exitCode);
            Assert.Equal("async-unknown", CommandTestStaticAsyncFallback.LastFallbackCommand);
            Assert.True(CommandTestStaticAsyncFallback.WasAsync);
        }

        public class CommandTestStaticFallback
        {
            public static string LastFallbackCommand { get; private set; }
            public static string[] LastFallbackArgs { get; private set; }

            public static void Reset()
            {
                LastFallbackCommand = null;
                LastFallbackArgs = null;
            }

            [Command]
            public void KnownCommand()
            {
                // Regular command
            }

            [FallbackCommand]
            public static void StaticFallbackHandler([Argument] string command, [Argument] string[] args)
            {
                LastFallbackCommand = command;
                LastFallbackArgs = args ?? Array.Empty<string>();
            }
        }

        public class CommandTestStaticAsyncFallback
        {
            public static string LastFallbackCommand { get; private set; }
            public static bool WasAsync { get; private set; }

            public static void Reset()
            {
                LastFallbackCommand = null;
                WasAsync = false;
            }

            [FallbackCommand]
            public static async Task<int> StaticAsyncFallbackHandler([Argument] string command, [Argument] string[]? args)
            {
                await Task.Delay(10); // Simulate async work
                LastFallbackCommand = command;
                WasAsync = true;
                return 99; // Custom exit code
            }
        }
    }
}