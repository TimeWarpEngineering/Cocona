using Cocona;
using Microsoft.Extensions.DependencyInjection;

// This file shows how route-based commands could work with class-based approach

var builder = CoconaApp.CreateBuilder(args);

// Register our route-based resolver before Cocona services
// builder.Services.AddTransient<ICoconaCommandResolver, RouteBasedCommandResolver>();

var app = builder.Build();

// Register class-based commands
app.AddCommands<GitCommands>();
app.AddCommands<DockerCommands>();
app.AddCommands<KubectlCommands>();

app.Run();

// ========================================
// Approach 1: Route attribute on methods
// ========================================

public class GitCommands
{
    [Route("git status")]
    public void Status()
    {
        Console.WriteLine("Executed: git status");
    }

    [Route("git commit")]
    public void Commit()
    {
        Console.WriteLine("Executed: git commit");
    }

    [Route("git commit --amend")]
    public void CommitAmend()
    {
        Console.WriteLine("Executed: git commit --amend");
    }

    [Route("git commit --amend --no-edit")]
    public void CommitAmendNoEdit()
    {
        Console.WriteLine("Executed: git commit --amend --no-edit");
    }

    [Route("git commit --message {message}")]
    [Route("git commit -m {message}")] // Multiple routes for same handler
    public void CommitWithMessage(string message)
    {
        Console.WriteLine($"Executed: git commit --message \"{message}\"");
    }

    [Route("git {*passthrough}")]
    public void GitPassthrough(string[] passthrough)
    {
        Console.WriteLine($"Executed: git {string.Join(" ", passthrough)} [PASSTHROUGH]");
    }
}

// ========================================
// Approach 2: Generic base class with route
// ========================================

public abstract class RouteCommand
{
    public abstract string Route { get; }
    public abstract void Execute();
}

public abstract class RouteCommand<TOptions>
{
    public abstract string Route { get; }
    public abstract void Execute(TOptions options);
}

// Example implementations
public class DockerRunEnhancedCommand : RouteCommand<DockerRunOptions>
{
    public override string Route => "docker run --enhance-logs {image}";
    
    public override void Execute(DockerRunOptions options)
    {
        Console.WriteLine($"Executed: docker run --enhance-logs {options.Image} [ENHANCED]");
    }
}

public class DockerRunOptions
{
    public string Image { get; set; } = "";
}

// ========================================
// Approach 3: Interface-based with route
// ========================================

public interface IRouteCommand
{
    string Route { get; }
}

public class DockerCommands : IRouteCommand
{
    // Could define route at class level for all methods
    public string Route => "docker";

    [Route("docker run --enhance-logs {image}")]
    public void RunEnhanced(string image)
    {
        Console.WriteLine($"Executed: docker run --enhance-logs {image} [ENHANCED]");
    }

    [Route("docker run {*passthrough}")]
    public void RunPassthrough(string[] passthrough)
    {
        Console.WriteLine($"Executed: docker run {string.Join(" ", passthrough)} [PASSTHROUGH]");
    }

    [Route("docker {*passthrough}")]
    public void DockerPassthrough(string[] passthrough)
    {
        Console.WriteLine($"Executed: docker {string.Join(" ", passthrough)} [PASSTHROUGH]");
    }
}

// ========================================
// Approach 4: Fluent configuration
// ========================================

public class KubectlCommands
{
    public void GetPodsEnhanced()
    {
        Console.WriteLine("Executed: kubectl get pods --watch --enhanced [OUR ENHANCEMENT]");
    }

    public void GetPodsWatch()
    {
        Console.WriteLine("Executed: kubectl get pods --watch [PASSTHROUGH]");
    }

    public void GetResource(string resource)
    {
        Console.WriteLine($"Executed: kubectl get {resource}");
    }

    public void KubectlPassthrough(string[] passthrough)
    {
        Console.WriteLine($"Executed: kubectl {string.Join(" ", passthrough)} [PASSTHROUGH]");
    }
}

// Extension method for fluent route configuration
public static class RouteCommandExtensions
{
    public static void AddCommandsWithRoutes<T>(this CoconaApp app) where T : class
    {
        // This would configure routes using a fluent API
        app.ConfigureRoutes<T>(routes =>
        {
            routes.ForMethod(nameof(KubectlCommands.GetPodsEnhanced))
                  .UseRoute("kubectl get pods --watch --enhanced");
                  
            routes.ForMethod(nameof(KubectlCommands.GetPodsWatch))
                  .UseRoute("kubectl get pods --watch");
                  
            routes.ForMethod(nameof(KubectlCommands.GetResource))
                  .UseRoute("kubectl get {resource}");
                  
            routes.ForMethod(nameof(KubectlCommands.KubectlPassthrough))
                  .UseRoute("kubectl {*passthrough}");
        });
    }
}

// ========================================
// Approach 5: Convention-based routing
// ========================================

[RoutePrefix("npm")]
public class NpmCommands
{
    // Method name becomes part of route: "npm install"
    public void Install(string package)
    {
        Console.WriteLine($"Executed: npm install {package}");
    }

    // Special naming convention for options
    public void Install_SaveDev(string package)
    {
        Console.WriteLine($"Executed: npm install {package} --save-dev");
    }

    // Explicit route overrides convention
    [Route("npm {*passthrough}")]
    public void Passthrough(string[] passthrough)
    {
        Console.WriteLine($"Executed: npm {string.Join(" ", passthrough)} [PASSTHROUGH]");
    }
}

// ========================================
// Proposed Route Attribute
// ========================================

[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = true)]
public class RouteAttribute : Attribute
{
    public string Pattern { get; }
    public int Order { get; set; } = 0; // For controlling match precedence
    
    public RouteAttribute(string pattern)
    {
        Pattern = pattern;
    }
}

[AttributeUsage(AttributeTargets.Class)]
public class RoutePrefixAttribute : Attribute
{
    public string Prefix { get; }
    
    public RoutePrefixAttribute(string prefix)
    {
        Prefix = prefix;
    }
}