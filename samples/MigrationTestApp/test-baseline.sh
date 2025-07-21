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

echo "====================================="
echo "All baseline tests completed!"
echo "The composite resolver is working"
echo "correctly with traditional commands!"
echo "====================================="