using System;

namespace Cocona;

/// <summary>
/// Specifies that the method should handle any unmatched commands.
/// The fallback command will be invoked when no registered command matches the input.
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = false, Inherited = false)]
public class FallbackCommandAttribute : Attribute
{
}