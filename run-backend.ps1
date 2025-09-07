# PowerShell script to build and run the SVG to GLB Converter Backend
# Run this script from the project root directory

Write-Host "Starting SVG to GLB Converter Backend..." -ForegroundColor Green
Write-Host "=======================================" -ForegroundColor Cyan

# Check if we're in the correct directory
if (-not (Test-Path "backend/SvgToGlbConverter.Api/SvgToGlbConverter.Api.csproj")) {
    Write-Host "Error: Please run this script from the project root directory!" -ForegroundColor Red
    Write-Host "Expected structure: backend/SvgToGlbConverter.Api/" -ForegroundColor Yellow
    exit 1
}

# Navigate to backend directory
Write-Host "Navigating to backend directory..." -ForegroundColor Blue
Set-Location "backend/SvgToGlbConverter.Api"

# Check if .NET is installed
Write-Host "Checking .NET installation..." -ForegroundColor Blue
try {
    $dotnetVersion = dotnet --version
    Write-Host "Success: .NET version: $dotnetVersion" -ForegroundColor Green
} catch {
    Write-Host "Error: .NET is not installed or not in PATH!" -ForegroundColor Red
    Write-Host "Please install .NET 9 SDK from https://dotnet.microsoft.com/download" -ForegroundColor Yellow
    exit 1
}

# Restore NuGet packages
Write-Host "Restoring NuGet packages..." -ForegroundColor Blue
dotnet restore
if ($LASTEXITCODE -ne 0) {
    Write-Host "Error: Failed to restore NuGet packages!" -ForegroundColor Red
    exit 1
}

# Build the project
Write-Host "Building the backend project..." -ForegroundColor Blue
dotnet build
if ($LASTEXITCODE -ne 0) {
    Write-Host "Error: Failed to build the project!" -ForegroundColor Red
    exit 1
}

Write-Host "Backend build completed successfully!" -ForegroundColor Green
Write-Host "" 

# Display startup information
Write-Host "Starting ASP.NET Core API server..." -ForegroundColor Magenta
Write-Host "==========================================" -ForegroundColor Cyan
Write-Host "Backend API URL: http://localhost:6600" -ForegroundColor Yellow
Write-Host "Swagger Documentation: http://localhost:6600/swagger" -ForegroundColor Yellow
Write-Host "Configured for frontend at: http://localhost:5600" -ForegroundColor Yellow
Write-Host "==========================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "Press Ctrl+C to stop the server" -ForegroundColor Gray
Write-Host ""

# Run the application
try {
    dotnet run
} catch {
    Write-Host "Error: Failed to start the backend server!" -ForegroundColor Red
    exit 1
} finally {
    # Return to original directory
    Set-Location "../.."
    Write-Host "Backend server stopped." -ForegroundColor Yellow
}
