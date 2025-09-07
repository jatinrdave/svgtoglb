# Development Guide - SVG to GLB Converter

This guide explains how to use the PowerShell scripts for building and running the SVG to GLB Converter application.

## 🚀 Quick Start Scripts

### Option 1: Start Everything (Recommended)
```powershell
.\start-dev.ps1
```
**What it does:**
- Starts both backend and frontend in separate PowerShell windows
- Backend runs on http://localhost:6600
- Frontend runs on http://localhost:5600  
- Automatically opens browser to the frontend
- Perfect for development work

### Option 2: Start Services Individually

**Backend Only:**
```powershell
.\run-backend.ps1
```
**What it does:**
- Builds and runs the ASP.NET Core API
- Runs on http://localhost:6600
- Shows Swagger documentation at http://localhost:6600/swagger

**Frontend Only:**
```powershell
.\run-frontend.ps1
```
**What it does:**
- Installs dependencies and builds Angular app
- Runs development server on http://localhost:5600
- Auto-reloads on file changes
- Opens browser automatically

### Option 3: Build for Production
```powershell
.\build-all.ps1
```
**What it does:**
- Builds both backend and frontend for production
- Creates optimized builds in `dist/` folder
- Ready for deployment

## 📋 Prerequisites

Make sure you have these installed:

### Required Software
- **✅ .NET 9 SDK** - [Download](https://dotnet.microsoft.com/download)
- **✅ Node.js 18+** - [Download](https://nodejs.org)
- **✅ PowerShell 5.0+** (included with Windows)

### Verification Commands
```powershell
# Check .NET
dotnet --version

# Check Node.js  
node --version
npm --version

# Check PowerShell
$PSVersionTable.PSVersion
```

## 🛠️ Script Details

### `start-dev.ps1` - Development Environment
- **Purpose**: Start both services for development
- **Features**:
  - Pre-flight dependency checks
  - Starts backend and frontend in separate windows
  - Shows service URLs and documentation links
  - Provides testing instructions

### `run-backend.ps1` - Backend Server
- **Purpose**: Build and run the ASP.NET Core API
- **Features**:
  - Checks .NET installation
  - Restores NuGet packages
  - Builds the project
  - Starts server on port 6600
  - Shows API endpoints and Swagger link

### `run-frontend.ps1` - Frontend Server  
- **Purpose**: Build and run the Angular application
- **Features**:
  - Checks Node.js and Angular CLI
  - Installs npm dependencies
  - Builds for development
  - Starts dev server on port 5600
  - Auto-opens browser

### `build-all.ps1` - Production Build
- **Purpose**: Create production-ready builds
- **Features**:
  - Builds backend in Release mode
  - Builds frontend with production optimizations
  - Creates deployment-ready files in `dist/`
  - Comprehensive error checking

## 🧪 Testing the Application

### Step 1: Start Development Environment
```powershell
.\start-dev.ps1
```

### Step 2: Test SVG Upload
1. **Open Browser**: http://localhost:5600
2. **Upload Test File**: Use the provided `test-logo.svg`
3. **Configure Options**: 
   - Extrusion Depth: 2.0
   - Material Color: #2196F3 (blue)
   - Curve Resolution: 20
4. **Convert**: Click "Convert to GLB"
5. **View 3D Model**: Switch to "3D Viewer" tab
6. **Download**: Click "Download GLB" to save the file

### Expected Results
- ✅ File uploads successfully
- ✅ SVG analysis shows dimensions and elements
- ✅ Conversion completes with progress bar
- ✅ 3D model appears in viewer
- ✅ Model can be rotated, zoomed, and downloaded

## 🐛 Troubleshooting

### Common Issues

**Script execution blocked:**
```powershell
Set-ExecutionPolicy -ExecutionPolicy RemoteSigned -Scope CurrentUser
```

**Backend won't start:**
- Check if port 6600 is available
- Verify .NET 9 SDK is installed
- Check for compilation errors

**Frontend won't start:**
- Check if port 5600 is available  
- Verify Node.js 18+ is installed
- Run `npm install` manually if needed

**Conversion fails:**
- Ensure backend is running on port 6600
- Check browser console for errors
- Verify SVG file is valid

### Port Conflicts
If ports 6600 or 5600 are in use:

**Backend Port Change:**
1. Edit `backend/SvgToGlbConverter.Api/Properties/launchSettings.json`
2. Update `applicationUrl` values
3. Update frontend service in `frontend/svg-glb-viewer/src/app/services/svg-converter.service.ts`

**Frontend Port Change:**
1. Edit `frontend/svg-glb-viewer/angular.json`
2. Update `serve.options.port`

## 📁 Project Structure

```
svgtoglb/
├── 📜 start-dev.ps1           # Start both services
├── 📜 run-backend.ps1         # Backend only  
├── 📜 run-frontend.ps1        # Frontend only
├── 📜 build-all.ps1           # Production build
├── 📜 test-logo.svg           # Sample SVG file
├── 🔧 backend/
│   └── SvgToGlbConverter.Api/ # ASP.NET Core API
├── 🎨 frontend/
│   └── svg-glb-viewer/        # Angular app
└── 📦 dist/                   # Production builds
    ├── backend/               # Built API
    └── frontend/              # Built web app
```

## 🚀 Deployment

### Production Build
```powershell
.\build-all.ps1
```

### Deploy Backend
```powershell
# Copy dist/backend/ to your server
# Run with:
dotnet SvgToGlbConverter.Api.dll
```

### Deploy Frontend
```powershell
# Copy dist/frontend/ to your web server
# Serve with any static file server (IIS, Nginx, Apache)
```

## 🔧 Development Tips

- **Hot Reload**: Frontend automatically reloads on changes
- **API Testing**: Use Swagger at http://localhost:6600/swagger
- **Debugging**: Use browser dev tools (F12) for frontend issues
- **Logs**: Backend logs appear in the PowerShell console
- **File Watching**: Both servers watch for file changes

## 📞 Support

If you encounter issues:
1. Check the console output for error messages
2. Verify all prerequisites are installed
3. Ensure ports 5600 and 6600 are available
4. Try running scripts individually to isolate issues
