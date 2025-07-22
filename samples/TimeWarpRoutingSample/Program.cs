using Cocona;
using TimeWarp.Cocona.Routing;

var builder = CoconaApp.CreateBuilder(args);

// Enable route-based command resolution
builder.Services.AddCoconaRouting();

var app = builder.Build();

// ========================================
// Basic Command Scenarios
// ========================================

// Scenario 1: Simple commands
app.AddRoute("status", () => 
{
    Console.WriteLine("Executed: status");
});

app.AddRoute("version", () => 
{
    Console.WriteLine("Executed: version");
});

// ========================================
// Sub-Command Scenarios
// ========================================

// Scenario 2: Basic sub-commands (route-based flat structure)
app.AddRoute("git status", () => 
{
    Console.WriteLine("Executed: git status");
});

app.AddRoute("git commit", () => 
{
    Console.WriteLine("Executed: git commit");
});

app.AddRoute("git push", () => 
{
    Console.WriteLine("Executed: git push");
});

// ========================================
// Option-Based Routing Scenarios
// ========================================

// Scenario 3: Route based on specific options
app.AddRoute("git commit --amend", () => 
{
    Console.WriteLine("Executed: git commit --amend");
});

app.AddRoute("git commit --amend --no-edit", () => 
{
    Console.WriteLine("Executed: git commit --amend --no-edit");
});

// Scenario 4: Options with values
app.AddRoute("git commit --message {message}", (string message) => 
{
    Console.WriteLine($"Executed: git commit --message \"{message}\"");
});

app.AddRoute("git log --max-count {count}", (int count) => 
{
    Console.WriteLine($"Executed: git log --max-count {count}");
});

// ========================================
// Pass-Through Scenarios
// ========================================

// Scenario 5: Sub-command pass-through
app.AddRoute("docker run --enhance-logs {image}", (string image) => 
{
    Console.WriteLine($"Executed: docker run --enhance-logs {image} [ENHANCED]");
});

app.AddRoute("docker run {*passthrough}", (string[] passthrough) => 
{
    Console.WriteLine($"Executed: docker run {string.Join(" ", passthrough)} [PASSTHROUGH]");
});

// Scenario 6: Top-level pass-through
app.AddRoute("docker build {*passthrough}", (string[] passthrough) => 
{
    Console.WriteLine($"Executed: docker build {string.Join(" ", passthrough)} [PASSTHROUGH]");
});

app.AddRoute("docker {*passthrough}", (string[] passthrough) => 
{
    Console.WriteLine($"Executed: docker {string.Join(" ", passthrough)} [PASSTHROUGH]");
});

// ========================================
// Complex Enhancement Scenarios
// ========================================

// Scenario 7: Enhancing existing CLI tools
app.AddRoute("kubectl get pods --watch --enhanced", () => 
{
    Console.WriteLine("Executed: kubectl get pods --watch --enhanced [OUR ENHANCEMENT]");
});

app.AddRoute("kubectl get pods --watch", () => 
{
    Console.WriteLine("Executed: kubectl get pods --watch [PASSTHROUGH]");
});

app.AddRoute("kubectl get {resource}", (string resource) => 
{
    Console.WriteLine($"Executed: kubectl get {resource}");
});

app.AddRoute("kubectl {*passthrough}", (string[] passthrough) => 
{
    Console.WriteLine($"Executed: kubectl {string.Join(" ", passthrough)} [PASSTHROUGH]");
});

// ========================================
// Mixed Positional and Option Scenarios
// ========================================

// Scenario 8: Combining positional args and options
app.AddRoute("npm install {package} --save-dev", (string package) => 
{
    Console.WriteLine($"Executed: npm install {package} --save-dev");
});

app.AddRoute("npm install {package} --save", (string package) => 
{
    Console.WriteLine($"Executed: npm install {package} --save");
});

app.AddRoute("npm install {package}", (string package) => 
{
    Console.WriteLine($"Executed: npm install {package}");
});

app.AddRoute("npm {*passthrough}", (string[] passthrough) => 
{
    Console.WriteLine($"Executed: npm {string.Join(" ", passthrough)} [PASSTHROUGH]");
});

// ========================================
// Option Order Independence Scenarios
// ========================================

// Scenario 9: These should match the same handler
// "git commit -m 'test' --amend" should match same as "git commit --amend -m 'test'"
app.AddRoute("git commit --amend --message {message}", (string message) => 
{
    Console.WriteLine($"Executed: git commit --amend --message \"{message}\" [ORDER INDEPENDENT]");
});

// ========================================
// Alias Scenarios
// ========================================

// Scenario 10: Option aliases (-m vs --message)
// Both "git commit -m 'test'" and "git commit --message 'test'" should match
app.AddRoute("git commit -m {message}", (string message) => 
{
    Console.WriteLine($"Executed: git commit -m \"{message}\" [ALIAS]");
});

// ========================================
// Ultimate Catch-All
// ========================================

// Scenario 11: Catch everything else
app.AddRoute("{*everything}", (string[] everything) => 
{
    Console.WriteLine($"Executed: {string.Join(" ", everything)} [ULTIMATE CATCH-ALL]");
});

app.Run();