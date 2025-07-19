# Fix Cocona Single-File Publishing Regression

## Overview
Cocona has a regression that breaks single-file published applications. When a .NET app is published as a single file, it crashes with `ArgumentNullException: Value cannot be null. (Parameter 'basePath')` during startup.

## Problem Statement
Commit 1b5fa9f introduced a change to fix stack overflow in non-writable directories, but this broke single-file published apps. The issue is in `BootstrapHostBuilder.cs`:

```csharp
var appLocation = Assembly.GetCallingAssembly().Location;
configuration.SetBasePath(Path.GetDirectoryName(appLocation)!);
```

In single-file published applications:
- `Assembly.Location` returns an empty string
- `Path.GetDirectoryName("")` returns null
- `SetBasePath(null)` throws ArgumentNullException

## Root Cause
Single-file published .NET applications bundle all assemblies into one executable. When run, they extract to a temporary directory, and `Assembly.Location` returns empty string because the assembly doesn't exist as a separate file on disk.

## Reproduction Steps
1. Create any Cocona application
2. Publish with: `dotnet publish -c Release --single-file`
3. Run the published executable
4. Application crashes immediately with basePath null error

## Proposed Fix
Update `BootstrapHostBuilder.cs` to handle single-file apps:

```csharp
var appLocation = Assembly.GetCallingAssembly().Location;
string basePath;

if (string.IsNullOrEmpty(appLocation))
{
    // Single-file app - use the executable's directory
    basePath = AppContext.BaseDirectory;
}
else
{
    // Regular app - use assembly's directory
    basePath = Path.GetDirectoryName(appLocation)!;
}

configuration.SetBasePath(basePath);
```

## Alternative Solutions
1. Use `AppContext.BaseDirectory` always (simpler but changes existing behavior)
2. Use `Environment.ProcessPath` for .NET 6+ (not compatible with older versions)
3. Fallback chain: try Location, then BaseDirectory, then CurrentDirectory

## Testing
- Test regular console app
- Test single-file published app
- Test in non-writable directory (original issue)
- Test with different .NET versions

## Impact
This regression affects all users who publish Cocona apps as single-file executables, which is a common deployment scenario for CLI tools.

## References
- Original fix commit: 1b5fa9f
- .NET single-file documentation: https://docs.microsoft.com/en-us/dotnet/core/deploying/single-file
- Related issue: Stack overflow in non-writable working directories