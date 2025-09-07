# PowerShell script to build both Backend and Frontend for SVG to GLB Converter
# This script builds both projects for production deployment

Write-Host "🔨 Building SVG to GLB Converter - Full Stack Build" -ForegroundColor Green
Write-Host "==================================================" -ForegroundColor Cyan
Write-Host ""

# Check if we're in the correct directory
if (-not (Test-Path "backend/SvgToGlbConverter.Api/SvgToGlbConverter.Api.csproj") -or -not (Test-Path "frontend/svg-glb-viewer/package.json")) {
    Write-Host "❌ Error: Please run this script from the project root directory!" -ForegroundColor Red
    Write-Host "Expected structure:" -ForegroundColor Yellow
    Write-Host "  - backend/SvgToGlbConverter.Api/" -ForegroundColor Yellow
    Write-Host "  - frontend/svg-glb-viewer/" -ForegroundColor Yellow
    exit 1
}

$buildErrors = $false

Write-Host "🔍 Pre-build checks..." -ForegroundColor Blue

# Check .NET
try {
    $dotnetVersion = dotnet --version
    Write-Host "✅ .NET version: $dotnetVersion" -ForegroundColor Green
} catch {
    Write-Host "❌ Error: .NET is not installed!" -ForegroundColor Red
    $buildErrors = $true
}

# Check Node.js
try {
    $nodeVersion = node --version
    Write-Host "✅ Node.js version: $nodeVersion" -ForegroundColor Green
} catch {
    Write-Host "❌ Error: Node.js is not installed!" -ForegroundColor Red
    $buildErrors = $true
}

if ($buildErrors) {
    Write-Host "🛑 Cannot proceed due to missing dependencies!" -ForegroundColor Red
    exit 1
}

Write-Host ""

# Build Backend
Write-Host "🔧 Building Backend API..." -ForegroundColor Magenta
Write-Host "━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━" -ForegroundColor Cyan

Set-Location "backend/SvgToGlbConverter.Api"

Write-Host "📦 Restoring NuGet packages..." -ForegroundColor Blue
dotnet restore
if ($LASTEXITCODE -ne 0) {
    Write-Host "❌ Backend: Failed to restore NuGet packages!" -ForegroundColor Red
    $buildErrors = $true
} else {
    Write-Host "✅ Backend: NuGet packages restored" -ForegroundColor Green
}

Write-Host "🔨 Building backend in Release mode..." -ForegroundColor Blue
dotnet build --configuration Release
if ($LASTEXITCODE -ne 0) {
    Write-Host "❌ Backend: Build failed!" -ForegroundColor Red
    $buildErrors = $true
} else {
    Write-Host "✅ Backend: Build successful" -ForegroundColor Green
}

Write-Host "📦 Publishing backend..." -ForegroundColor Blue
dotnet publish --configuration Release --output "../../dist/backend"
if ($LASTEXITCODE -ne 0) {
    Write-Host "❌ Backend: Publish failed!" -ForegroundColor Red
    $buildErrors = $true
} else {
    Write-Host "✅ Backend: Published to dist/backend" -ForegroundColor Green
}

Set-Location "../.."

Write-Host ""

# Build Frontend
Write-Host "🎨 Building Frontend App..." -ForegroundColor Magenta
Write-Host "━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━" -ForegroundColor Cyan

Set-Location "frontend/svg-glb-viewer"

Write-Host "📦 Installing npm dependencies..." -ForegroundColor Blue
npm install
if ($LASTEXITCODE -ne 0) {
    Write-Host "❌ Frontend: Failed to install dependencies!" -ForegroundColor Red
    $buildErrors = $true
} else {
    Write-Host "✅ Frontend: Dependencies installed" -ForegroundColor Green
}

Write-Host "🔨 Building frontend for production..." -ForegroundColor Blue
ng build --configuration production
if ($LASTEXITCODE -ne 0) {
    Write-Host "❌ Frontend: Build failed!" -ForegroundColor Red
    $buildErrors = $true
} else {
    Write-Host "✅ Frontend: Build successful" -ForegroundColor Green
    
    # Copy frontend build to dist folder
    Write-Host "📁 Copying frontend build to dist/frontend..." -ForegroundColor Blue
    if (Test-Path "../../dist/frontend") {
        Remove-Item "../../dist/frontend" -Recurse -Force
    }
    Copy-Item "dist/svg-glb-viewer" "../../dist/frontend" -Recurse
    Write-Host "✅ Frontend: Copied to dist/frontend" -ForegroundColor Green
}

Set-Location "../.."

Write-Host ""

# Build Summary
Write-Host "📋 Build Summary" -ForegroundColor Magenta
Write-Host "━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━" -ForegroundColor Cyan

if ($buildErrors) {
    Write-Host "❌ Build completed with ERRORS!" -ForegroundColor Red
    Write-Host "Please check the error messages above and fix the issues." -ForegroundColor Yellow
    exit 1
} else {
    Write-Host "✅ All builds completed successfully!" -ForegroundColor Green
    Write-Host ""
    Write-Host "📁 Build Output:" -ForegroundColor Yellow
    Write-Host "  🔧 Backend: dist/backend/" -ForegroundColor Cyan
    Write-Host "  🎨 Frontend: dist/frontend/" -ForegroundColor Cyan
    Write-Host ""
    Write-Host "🚀 Ready for deployment!" -ForegroundColor Green
    Write-Host ""
    Write-Host "💡 To run the built applications:" -ForegroundColor Gray
    Write-Host "  Backend: dotnet dist/backend/SvgToGlbConverter.Api.dll" -ForegroundColor Gray
    Write-Host "  Frontend: Serve the dist/frontend/ folder with any web server" -ForegroundColor Gray
}
