# Publishing to Local NuGet Feed

This guide explains how to build and publish Cocona packages to a local NuGet feed for testing.

## Prerequisites

- Local NuGet feed directory at `~/local-nuget-feed/`
- .NET SDK installed

## Quick Commands

To publish all Cocona packages to the local NuGet feed:

```bash
# Navigate to the project root
cd /home/steventcramer/worktrees/github.com/TimeWarpEngineering/Cocona/default-command

# Pack and publish all three main packages
dotnet pack ./src/Cocona.Core/Cocona.Core.csproj -c Release -o ~/local-nuget-feed/
dotnet pack ./src/Cocona/Cocona.csproj -c Release -o ~/local-nuget-feed/
dotnet pack ./src/Cocona.Lite/Cocona.Lite.csproj -c Release -o ~/local-nuget-feed/
```

## Version Management

The version is controlled by properties in `src/Directory.Build.props`:
- `VersionPrefix` - The main version number (e.g., `2.3.0`)
- `VersionSuffix` - The pre-release suffix (e.g., `fallback3`)

To update the version:
1. Edit `src/Directory.Build.props`
2. Update `VersionSuffix` to a new value
3. Rebuild and republish

## Verifying Published Packages

To check what packages are in the local feed:

```bash
ls ~/local-nuget-feed/ | grep -E "Cocona\.(Core|Lite)?\..*\.nupkg"
```

## Using the Local Feed

To use the local feed in your projects, add a `nuget.config` file to your project:

```xml
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <add key="LocalCocona" value="/home/steventcramer/local-nuget-feed" />
  </packageSources>
</configuration>
```

Then reference the specific version:
```xml
<PackageReference Include="Cocona" Version="2.3.0-fallback3" />
```

## Package Structure

The Cocona project produces three main packages:
1. **Cocona.Core** - Core functionality without Microsoft.Extensions dependencies
2. **Cocona** - Full framework with DI, hosting, and configuration support
3. **Cocona.Lite** - Lightweight version for simple scenarios

## Troubleshooting

### Package Already Exists
If you get an error about the package already existing, either:
- Delete the existing package: `rm ~/local-nuget-feed/Cocona*.2.3.0-fallback3.nupkg`
- Update the version suffix in `src/Directory.Build.props`

### Build Errors
Always build in Release mode before packing:
```bash
dotnet build -c Release
```

### Missing Output Directory
The `-o` parameter is required to specify the output directory. Without it, packages are created in the project's `bin/Release/` directory.