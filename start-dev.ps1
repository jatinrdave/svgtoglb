# PowerShell script to start both Backend and Frontend for SVG to GLB Converter
# This script starts both services in parallel for development

Write-Host "SVG to GLB Converter - Full Stack Development Environment" -ForegroundColor Green
Write-Host "===========================================================" -ForegroundColor Cyan
Write-Host ""

# Check if we're in the correct directory
if (-not (Test-Path "backend/SvgToGlbConverter.Api/SvgToGlbConverter.Api.csproj") -or -not (Test-Path "frontend/svg-glb-viewer/package.json")) {
    Write-Host "Error: Please run this script from the project root directory!" -ForegroundColor Red
    Write-Host "Expected structure:" -ForegroundColor Yellow
    Write-Host "  - backend/SvgToGlbConverter.Api/" -ForegroundColor Yellow
    Write-Host "  - frontend/svg-glb-viewer/" -ForegroundColor Yellow
    exit 1
}

Write-Host "Pre-flight checks..." -ForegroundColor Blue

# Check .NET
try {
    $dotnetVersion = dotnet --version
    Write-Host "✅ .NET version: $dotnetVersion" -ForegroundColor Green
} catch {
    Write-Host "Error: .NET is not installed!" -ForegroundColor Red
    exit 1
}

# Check Node.js
try {
    $nodeVersion = node --version
    Write-Host "✅ Node.js version: $nodeVersion" -ForegroundColor Green
} catch {
    Write-Host "Error: Node.js is not installed!" -ForegroundColor Red
    exit 1
}

Write-Host ""
Write-Host "Services Configuration:" -ForegroundColor Magenta
Write-Host "Backend API: http://localhost:6600" -ForegroundColor Yellow
Write-Host "Frontend App: http://localhost:5600" -ForegroundColor Yellow
Write-Host "API Documentation: http://localhost:6600/swagger" -ForegroundColor Yellow
Write-Host ""

Write-Host "Starting both services..." -ForegroundColor Blue
Write-Host ""

# Function to start backend in a new window
function Start-Backend {
    Write-Host "Starting Backend API..." -ForegroundColor Blue
    Start-Process powershell -ArgumentList "-NoExit", "-Command", "& '.\run-backend.ps1'"
}

# Function to start frontend in a new window  
function Start-Frontend {
    Write-Host "Starting Frontend App..." -ForegroundColor Blue
    Start-Sleep -Seconds 3
    Start-Process powershell -ArgumentList "-NoExit", "-Command", "& '.\run-frontend.ps1'"
}

# Start both services
try {
    Start-Backend
    Start-Frontend
    
    Write-Host "✅ Both services are starting in separate windows!" -ForegroundColor Green
    Write-Host ""
    Write-Host "Development Status:" -ForegroundColor Magenta
    Write-Host "  Backend: Starting in separate PowerShell window" -ForegroundColor Cyan
    Write-Host "  Frontend: Starting in separate PowerShell window" -ForegroundColor Cyan
    Write-Host ""
    Write-Host "Please wait for both services to fully start..." -ForegroundColor Yellow
    Write-Host "Frontend will automatically open in your browser" -ForegroundColor Yellow
    Write-Host ""
    Write-Host "To stop services: Close the respective PowerShell windows or press Ctrl+C in each" -ForegroundColor Gray
    Write-Host ""
    Write-Host "Test the application:" -ForegroundColor Magenta
    Write-Host "  1. Wait for both services to start" -ForegroundColor Cyan
    Write-Host "  2. Browser should open to http://localhost:5600" -ForegroundColor Cyan
    Write-Host "  3. Upload the test-logo.svg file from the project root" -ForegroundColor Cyan
    Write-Host "  4. Click 'Convert to GLB' and view the 3D model!" -ForegroundColor Cyan
    Write-Host ""
    
    # Keep this window open to show status
    Write-Host "Press any key to close this status window..." -ForegroundColor Gray
    $null = $Host.UI.RawUI.ReadKey("NoEcho,IncludeKeyDown")
    
} catch {
    Write-Host "Error: Failed to start development environment!" -ForegroundColor Red
    Write-Host $_.Exception.Message -ForegroundColor Red
    exit 1
}
