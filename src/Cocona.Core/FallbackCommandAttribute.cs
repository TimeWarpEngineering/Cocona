using System;

namespace Cocona;

/// <summary>
/// Specifies that the method should handle any unmatched commands.
/// The fallback command will be invoked when no registered command matches the input.
/// 
/// The fallback method can be synchronous or asynchronous, supporting the following return types:
/// - void
/// - int (exit code)
/// - Task
/// - Task&lt;int&gt; (async with exit code)
/// - ValueTask
/// - ValueTask&lt;int&gt; (async with exit code)
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = false, Inherited = false)]
public class FallbackCommandAttribute : Attribute
{
    /// <summary>
    /// Gets or sets whether this fallback command should override built-in help options (--help, -h).
    /// When true, the fallback command will intercept help requests before the built-in help handler.
    /// Default is false for backward compatibility.
    /// </summary>
    public bool OverrideBuiltInHelp { get; set; } = false;
}