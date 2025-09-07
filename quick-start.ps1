# Quick Start Script for SVG to GLB Converter
# Simple script without special characters that might cause encoding issues

Write-Host "=== SVG to GLB Converter - Development Environment ===" -ForegroundColor Green
Write-Host ""

# Check prerequisites
Write-Host "Checking prerequisites..." -ForegroundColor Blue

# Check .NET
try {
    $dotnetVersion = dotnet --version
    Write-Host "SUCCESS: .NET version $dotnetVersion found" -ForegroundColor Green
} catch {
    Write-Host "ERROR: .NET not found! Please install .NET 9 SDK" -ForegroundColor Red
    exit 1
}

# Check Node.js
try {
    $nodeVersion = node --version
    Write-Host "SUCCESS: Node.js version $nodeVersion found" -ForegroundColor Green
} catch {
    Write-Host "ERROR: Node.js not found! Please install Node.js 18+" -ForegroundColor Red
    exit 1
}

Write-Host ""
Write-Host "=== Starting Development Servers ===" -ForegroundColor Cyan
Write-Host "Backend API: http://localhost:6600" -ForegroundColor Yellow
Write-Host "Frontend App: http://localhost:5600" -ForegroundColor Yellow
Write-Host "API Docs: http://localhost:6600/swagger" -ForegroundColor Yellow
Write-Host ""

# Start backend in new window
Write-Host "Starting Backend..." -ForegroundColor Blue
Start-Process powershell -ArgumentList "-NoExit", "-Command", "cd '$PWD'; .\run-backend.ps1"

# Wait a moment then start frontend
Write-Host "Starting Frontend..." -ForegroundColor Blue
Start-Sleep -Seconds 2
Start-Process powershell -ArgumentList "-NoExit", "-Command", "cd '$PWD'; .\run-frontend.ps1"

Write-Host ""
Write-Host "SUCCESS: Both services are starting!" -ForegroundColor Green
Write-Host ""
Write-Host "NEXT STEPS:" -ForegroundColor Magenta
Write-Host "1. Wait for both services to fully start" -ForegroundColor White
Write-Host "2. Browser should open automatically to http://localhost:5600" -ForegroundColor White
Write-Host "3. Upload the test-logo.svg file to test the converter" -ForegroundColor White
Write-Host "4. To stop: Close the PowerShell windows or press Ctrl+C" -ForegroundColor White
Write-Host ""
Write-Host "Press any key to close this window..." -ForegroundColor Gray
$null = $Host.UI.RawUI.ReadKey("NoEcho,IncludeKeyDown")
