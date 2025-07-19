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
}