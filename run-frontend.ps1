# PowerShell script to build and run the SVG to GLB Converter Frontend
# Run this script from the project root directory

Write-Host "Starting SVG to GLB Converter Frontend..." -ForegroundColor Green
Write-Host "=========================================" -ForegroundColor Cyan

# Check if we're in the correct directory
if (-not (Test-Path "frontend/svg-glb-viewer/package.json")) {
    Write-Host "Error: Please run this script from the project root directory!" -ForegroundColor Red
    Write-Host "Expected structure: frontend/svg-glb-viewer/" -ForegroundColor Yellow
    exit 1
}

# Navigate to frontend directory
Write-Host "Navigating to frontend directory..." -ForegroundColor Blue
Set-Location "frontend/svg-glb-viewer"

# Check if Node.js is installed
Write-Host "Checking Node.js installation..." -ForegroundColor Blue
try {
    $nodeVersion = node --version
    Write-Host "Success: Node.js version: $nodeVersion" -ForegroundColor Green
} catch {
    Write-Host "Error: Node.js is not installed or not in PATH!" -ForegroundColor Red
    Write-Host "Please install Node.js 18+ from https://nodejs.org" -ForegroundColor Yellow
    exit 1
}

# Check if npm is available
try {
    $npmVersion = npm --version
    Write-Host "Success: npm version: $npmVersion" -ForegroundColor Green
} catch {
    Write-Host "Error: npm is not available!" -ForegroundColor Red
    exit 1
}

# Check if Angular CLI is available
Write-Host "Checking Angular CLI..." -ForegroundColor Blue
try {
    $ngOutput = ng version --json 2>$null
    if ($LASTEXITCODE -eq 0) {
        $ngVersion = ($ngOutput | ConvertFrom-Json).'@angular/cli'
        Write-Host "Success: Angular CLI version: $ngVersion" -ForegroundColor Green
    } else {
        throw "Angular CLI not found"
    }
} catch {
    Write-Host "Warning: Angular CLI not found globally. Installing..." -ForegroundColor Yellow
    npm install -g @angular/cli
    if ($LASTEXITCODE -ne 0) {
        Write-Host "Error: Failed to install Angular CLI!" -ForegroundColor Red
        exit 1
    }
}

# Install dependencies
Write-Host "Installing npm dependencies..." -ForegroundColor Blue
npm install
if ($LASTEXITCODE -ne 0) {
    Write-Host "Error: Failed to install npm dependencies!" -ForegroundColor Red
    exit 1
}

# Build the project
Write-Host "Building the frontend project..." -ForegroundColor Blue
ng build --configuration development
if ($LASTEXITCODE -ne 0) {
    Write-Host "Error: Failed to build the frontend project!" -ForegroundColor Red
    exit 1
}

Write-Host "Frontend build completed successfully!" -ForegroundColor Green
Write-Host ""

# Display startup information
Write-Host "Starting Angular development server..." -ForegroundColor Magenta
Write-Host "============================================" -ForegroundColor Cyan
Write-Host "Frontend URL: http://localhost:5600" -ForegroundColor Yellow
Write-Host "Connects to backend: http://localhost:6600" -ForegroundColor Yellow
Write-Host "Mobile-friendly responsive design" -ForegroundColor Yellow
Write-Host "============================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "Press Ctrl+C to stop the development server" -ForegroundColor Gray
Write-Host "The browser should automatically open to http://localhost:5600" -ForegroundColor Gray
Write-Host ""

# Start the development server
try {
    ng serve --port 5600 --open
} catch {
    Write-Host "Error: Failed to start the frontend development server!" -ForegroundColor Red
    exit 1
} finally {
    # Return to original directory
    Set-Location "../.."
    Write-Host "Frontend development server stopped." -ForegroundColor Yellow
}
