using Cocona;
using Cocona.Command;
using Cocona.Command.RouteBasedResolver;
using Cocona.CommandLine;
using Cocona.Routing;
using Microsoft.Extensions.DependencyInjection;
using System.Diagnostics;

// This sample demonstrates using route-based commands to enhance existing CLI tools
// The pattern allows you to intercept specific command patterns while passing through
// everything else to the original tool

var builder = CoconaApp.CreateBuilder(args);

// Register endpoint collection and builder
builder.Services.AddSingleton<EndpointCollection>();
builder.Services.AddSingleton<IEndpointCollectionBuilder, EndpointCollectionBuilder>();

// Register the composite resolver that tries route-based first, then falls back to traditional
builder.Services.AddTransient<RouteBasedCommandResolver>();
builder.Services.AddTransient<CoconaCommandResolver>();
builder.Services.AddTransient<ICoconaCommandResolver>(provider =>
{
    var resolvers = new ICoconaCommandResolver[]
    {
        provider.GetRequiredService<RouteBasedCommandResolver>(),
        provider.GetRequiredService<CoconaCommandResolver>()
    };
    return new CompositeCommandResolver(resolvers);
});

var app = builder.Build();

// =============================================================================
// Scenario 1: Enhancing Git with additional features
// =============================================================================

// Add auto-formatting to git commit
app.AddRoute("git commit --auto-format {*args}", (string[] args) =>
{
    Console.WriteLine("[ENHANCED] Running code formatter before commit...");
    
    // Run code formatter
    Process.Start("dotnet", "format")?.WaitForExit();
    
    // Pass through to real git commit
    var gitArgs = $"commit {string.Join(" ", args)}";
    Console.WriteLine($"[ENHANCED] Executing: git {gitArgs}");
    Process.Start("git", gitArgs)?.WaitForExit();
});

// Add verbose logging to git push
app.AddRoute("git push --verbose-log {*args}", (string[] args) =>
{
    Console.WriteLine("[ENHANCED] Git push with verbose logging enabled");
    Console.WriteLine("[ENHANCED] Capturing detailed network traffic...");
    
    // Set environment variables for verbose output
    var psi = new ProcessStartInfo("git", $"push {string.Join(" ", args)}")
    {
        Environment = { ["GIT_TRACE"] = "1", ["GIT_CURL_VERBOSE"] = "1" }
    };
    Process.Start(psi)?.WaitForExit();
});

// Pass through all other git commands
app.AddRoute("git {*args}", (string[] args) =>
{
    var psi = new ProcessStartInfo("git", string.Join(" ", args))
    {
        UseShellExecute = false
    };
    Process.Start(psi)?.WaitForExit();
});

// =============================================================================
// Scenario 2: Enhancing Docker with logging and monitoring
// =============================================================================

// Add automatic logging volume to docker run
app.AddRoute("docker run --auto-logs {image} {*args}", (string image, string[] args) =>
{
    var logDir = Path.Combine(Environment.CurrentDirectory, "docker-logs", image.Replace('/', '-'));
    Directory.CreateDirectory(logDir);
    
    Console.WriteLine($"[ENHANCED] Auto-mounting log directory: {logDir}");
    
    var dockerArgs = $"run -v {logDir}:/var/log {image} {string.Join(" ", args)}";
    Process.Start("docker", dockerArgs)?.WaitForExit();
});

// Add resource monitoring to docker run
app.AddRoute("docker run --monitor {image} {*args}", (string image, string[] args) =>
{
    Console.WriteLine($"[ENHANCED] Starting container with resource monitoring for: {image}");
    
    var dockerArgs = $"run --name monitor-{Guid.NewGuid():N} {image} {string.Join(" ", args)}";
    var process = Process.Start("docker", dockerArgs);
    
    // Start monitoring in background
    Task.Run(async () =>
    {
        while (!process.HasExited)
        {
            await Task.Delay(5000);
            Process.Start("docker", $"stats --no-stream monitor-{process.Id}");
        }
    });
    
    process?.WaitForExit();
});

// Enhanced docker build with caching
app.AddRoute("docker build --smart-cache {*args}", (string[] args) =>
{
    Console.WriteLine("[ENHANCED] Docker build with smart caching");
    
    // Check if we should use buildkit
    var psi = new ProcessStartInfo("docker", $"build {string.Join(" ", args)}")
    {
        Environment = { ["DOCKER_BUILDKIT"] = "1" }
    };
    
    Console.WriteLine("[ENHANCED] Using BuildKit for improved caching");
    Process.Start(psi)?.WaitForExit();
});

// Pass through other docker commands
app.AddRoute("docker {*args}", (string[] args) =>
{
    Process.Start("docker", string.Join(" ", args))?.WaitForExit();
});

// =============================================================================
// Scenario 3: Enhancing kubectl with safety features
// =============================================================================

// Add confirmation to kubectl delete
app.AddRoute("kubectl delete --confirm {resource} {name} {*args}", (string resource, string name, string[] args) =>
{
    Console.WriteLine($"[SAFETY] About to delete {resource}/{name}");
    Console.Write("Are you sure? (yes/no): ");
    
    var response = Console.ReadLine();
    if (response?.ToLower() == "yes")
    {
        var kubectlArgs = $"delete {resource} {name} {string.Join(" ", args)}";
        Process.Start("kubectl", kubectlArgs)?.WaitForExit();
    }
    else
    {
        Console.WriteLine("[SAFETY] Delete operation cancelled");
    }
});

// Add dry-run by default to kubectl apply in production
app.AddRoute("kubectl apply --production {*args}", (string[] args) =>
{
    Console.WriteLine("[ENHANCED] Running kubectl apply with dry-run first...");
    
    // First do a dry run
    var dryRunArgs = $"apply --dry-run=client {string.Join(" ", args)}";
    var dryRun = Process.Start("kubectl", dryRunArgs);
    dryRun?.WaitForExit();
    
    if (dryRun?.ExitCode == 0)
    {
        Console.Write("Dry run successful. Apply for real? (yes/no): ");
        if (Console.ReadLine()?.ToLower() == "yes")
        {
            Process.Start("kubectl", $"apply {string.Join(" ", args)}")?.WaitForExit();
        }
    }
});

// Pass through other kubectl commands
app.AddRoute("kubectl {*args}", (string[] args) =>
{
    Process.Start("kubectl", string.Join(" ", args))?.WaitForExit();
});

// =============================================================================
// Scenario 4: Enhancing npm with better defaults
// =============================================================================

// Auto-save dependencies when installing
app.AddRoute("npm install --auto-save {package} {*args}", (string package, string[] args) =>
{
    Console.WriteLine($"[ENHANCED] Installing {package} with auto-save");
    
    // Determine if it's likely a dev dependency
    var devPackages = new[] { "jest", "eslint", "prettier", "typescript", "@types/" };
    var isDevDependency = devPackages.Any(dp => package.Contains(dp, StringComparison.OrdinalIgnoreCase));
    
    var saveFlag = isDevDependency ? "--save-dev" : "--save";
    var npmArgs = $"install {package} {saveFlag} {string.Join(" ", args)}";
    
    Console.WriteLine($"[ENHANCED] Detected as {(isDevDependency ? "dev" : "production")} dependency");
    Process.Start("npm", npmArgs)?.WaitForExit();
});

// Add audit to npm install
app.AddRoute("npm install --secure {*args}", (string[] args) =>
{
    Console.WriteLine("[ENHANCED] Running security audit before install...");
    
    // Run audit first
    var audit = Process.Start("npm", "audit");
    audit?.WaitForExit();
    
    if (audit?.ExitCode != 0)
    {
        Console.Write("Security vulnerabilities found. Continue anyway? (yes/no): ");
        if (Console.ReadLine()?.ToLower() != "yes")
        {
            return;
        }
    }
    
    Process.Start("npm", $"install {string.Join(" ", args)}")?.WaitForExit();
});

// Pass through other npm commands
app.AddRoute("npm {*args}", (string[] args) =>
{
    Process.Start("npm", string.Join(" ", args))?.WaitForExit();
});

// =============================================================================
// Scenario 5: Creating a meta-CLI that enhances multiple tools
// =============================================================================

// Universal --explain flag that shows what a command will do
app.AddRoute("{tool} --explain {*args}", (string tool, string[] args) =>
{
    Console.WriteLine($"[EXPLAIN] Command: {tool} {string.Join(" ", args)}");
    Console.WriteLine($"[EXPLAIN] This command will:");
    
    // Add explanations for common commands
    var explanations = new Dictionary<string, Func<string[], string>>
    {
        ["git"] = GitExplainer,
        ["docker"] = DockerExplainer,
        ["kubectl"] = KubectlExplainer,
        ["npm"] = NpmExplainer
    };
    
    if (explanations.TryGetValue(tool, out var explainer))
    {
        Console.WriteLine(explainer(args));
    }
    else
    {
        Console.WriteLine($"Execute the {tool} command with the provided arguments");
    }
});

// Universal --time flag that measures execution time
app.AddRoute("{tool} --time {*args}", (string tool, string[] args) =>
{
    var stopwatch = Stopwatch.StartNew();
    
    var process = Process.Start(tool, string.Join(" ", args));
    process?.WaitForExit();
    
    stopwatch.Stop();
    Console.WriteLine($"\n[TIMING] Command completed in {stopwatch.Elapsed.TotalSeconds:F2} seconds");
});

app.Run();

// Helper methods for the explain feature
static string GitExplainer(string[] args)
{
    if (args.Length == 0) return "Show git help";
    
    return args[0] switch
    {
        "commit" => "Create a new commit with staged changes",
        "push" => "Upload local commits to remote repository",
        "pull" => "Download and merge remote changes",
        "status" => "Show the working tree status",
        "log" => "Show commit history",
        _ => $"Execute git {args[0]} subcommand"
    };
}

static string DockerExplainer(string[] args)
{
    if (args.Length == 0) return "Show docker help";
    
    return args[0] switch
    {
        "run" => "Create and run a new container from an image",
        "build" => "Build an image from a Dockerfile",
        "ps" => "List running containers",
        "images" => "List available images",
        _ => $"Execute docker {args[0]} subcommand"
    };
}

static string KubectlExplainer(string[] args)
{
    if (args.Length == 0) return "Show kubectl help";
    
    return args[0] switch
    {
        "apply" => "Apply configuration changes to resources",
        "get" => "Display one or many resources",
        "delete" => "Delete resources",
        "describe" => "Show details of a specific resource",
        _ => $"Execute kubectl {args[0]} subcommand"
    };
}

static string NpmExplainer(string[] args)
{
    if (args.Length == 0) return "Show npm help";
    
    return args[0] switch
    {
        "install" => "Install package dependencies",
        "run" => "Run a script defined in package.json",
        "test" => "Run the test script",
        "publish" => "Publish package to registry",
        _ => $"Execute npm {args[0]} subcommand"
    };
}