using Cocona;

// This file shows potential new API methods specifically for route-based commands

var builder = CoconaApp.CreateBuilder(args);
var app = builder.Build();

// ========================================
// Option 1: AddRoute method (distinct from AddCommand)
// ========================================

// Makes it clear this is route-based matching
app.AddRoute("git status", () => 
{
    Console.WriteLine("Executed: git status");
});

app.AddRoute("git commit --amend", () => 
{
    Console.WriteLine("Executed: git commit --amend");
});

app.AddRoute("git commit --message {message}", (string message) => 
{
    Console.WriteLine($"Executed: git commit --message \"{message}\"");
});

// ========================================
// Option 2: MapCommand (like ASP.NET Core's MapGet/MapPost)
// ========================================

// Familiar to ASP.NET Core developers
app.MapCommand("docker run --enhance-logs {image}", (string image) => 
{
    Console.WriteLine($"Executed: docker run --enhance-logs {image} [ENHANCED]");
});

app.MapCommand("docker run {*passthrough}", (string[] passthrough) => 
{
    Console.WriteLine($"Executed: docker run {string.Join(" ", passthrough)} [PASSTHROUGH]");
});

// ========================================
// Option 3: Route builder pattern
// ========================================

app.MapCommandRoute("kubectl get pods")
   .WithOption("--watch")
   .WithOption("--enhanced")
   .To(() => Console.WriteLine("Executed: kubectl get pods --watch --enhanced [OUR ENHANCEMENT]"));

app.MapCommandRoute("kubectl get {resource}")
   .To((string resource) => Console.WriteLine($"Executed: kubectl get {resource}"));

// ========================================
// Option 4: Explicit route configuration
// ========================================

app.UseRouteBasedCommands(routes =>
{
    routes.Add("npm install {package} --save-dev", (string package) => 
        Console.WriteLine($"Executed: npm install {package} --save-dev"));
    
    routes.Add("npm install {package}", (string package) => 
        Console.WriteLine($"Executed: npm install {package}"));
    
    routes.AddPassthrough("npm {*args}", (string[] args) => 
        Console.WriteLine($"Executed: npm {string.Join(" ", args)} [PASSTHROUGH]"));
});

// ========================================
// Option 5: Extension methods for common patterns
// ========================================

// Special methods for common enhancement scenarios
app.MapEnhancement("git commit", enhancedOptions: "--verbose --enhanced")
   .WithOriginalPassthrough()
   .OnEnhanced(() => Console.WriteLine("Enhanced git commit"))
   .OnPassthrough((args) => Console.WriteLine($"Original git commit {string.Join(" ", args)}"));

// Wrap existing CLI tool
app.WrapCliTool("docker")
   .Enhance("run --enhance-logs {image}", (string image) => 
       Console.WriteLine($"Enhanced: docker run {image}"))
   .PassthroughEverythingElse();

// ========================================
// Option 6: Route table registration
// ========================================

var routeTable = new CommandRouteTable
{
    { "git status", GitHandlers.Status },
    { "git commit --amend", GitHandlers.CommitAmend },
    { "git commit -m {message}", GitHandlers.CommitWithMessage },
    { "git {*}", GitHandlers.Passthrough }
};

app.UseRouteTable(routeTable);

// ========================================
// Option 7: Attribute-based with route registration
// ========================================

// Register all classes with [RouteCommand] attribute
app.AddRouteCommands(typeof(Program).Assembly);

[RouteCommand]
public class GitRouteCommands
{
    [Route("git log --oneline --graph")]
    public void LogPretty() => Console.WriteLine("Executed: git log --oneline --graph");
}

// Static class for examples
public static class GitHandlers
{
    public static void Status() => Console.WriteLine("Executed: git status");
    public static void CommitAmend() => Console.WriteLine("Executed: git commit --amend");
    public static void CommitWithMessage(string message) => Console.WriteLine($"Executed: git commit -m \"{message}\"");
    public static void Passthrough(string[] args) => Console.WriteLine($"Executed: git {string.Join(" ", args)} [PASSTHROUGH]");
}

app.Run();