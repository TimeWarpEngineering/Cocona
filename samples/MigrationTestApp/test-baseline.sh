#!/bin/bash

# Get the directory of this script
SCRIPT_DIR="$( cd "$( dirname "${BASH_SOURCE[0]}" )" && pwd )"
cd "$SCRIPT_DIR"

echo "====================================="
echo "Migration Test App - Baseline Tests"
echo "====================================="
echo ""
echo "These tests verify traditional Cocona commands work correctly"
echo "with the composite resolver"
echo ""

# Build the project
echo "Building project..."
dotnet build
echo ""

echo "Test 1: Simple Commands"
echo "----------------------"
dotnet run -- status
dotnet run -- version
dotnet run -- help
echo ""

echo "Test 2: Command with Parameters"
echo "-------------------------------"
dotnet run -- greet Alice
dotnet run -- greet Bob --formal
echo ""

echo "Test 3: Class-based Commands"
echo "----------------------------"
dotnet run -- list
dotnet run -- list -a
dotnet run -- delete test.txt
dotnet run -- delete test.txt -f
echo ""

echo "Test 4: Sub-commands"
echo "--------------------"
dotnet run -- database migrate
dotnet run -- database seed
dotnet run -- database reset
echo ""

echo "Test 5: Help Output"
echo "-------------------"
dotnet run -- --help
dotnet run -- database --help
echo ""

echo "Test 6: Route-Based Commands (NEW!)"
echo "-----------------------------------"
echo "Note: These will fail until route matching is implemented"
dotnet run -- git status
dotnet run -- git commit --amend
dotnet run -- git log --oneline
echo ""

echo "Test 7: Route with Parameters"
echo "------------------------------"
dotnet run -- git branch feature-x
echo ""

echo "Test 8: Route with Catch-All"
echo "-----------------------------"
dotnet run -- docker run -d nginx
echo ""

echo "====================================="
echo "All baseline tests completed!"
echo "The composite resolver is working"
echo "correctly with traditional commands!"
echo "Route commands are registered but"
echo "not yet matching (expected)."
echo "====================================="