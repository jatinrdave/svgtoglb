# Setup Guide

Complete step-by-step guide to set up and run the SVG to GLB Converter application.

## System Requirements

### Development Environment
- **Operating System**: Windows 10/11, macOS 10.14+, or Ubuntu 18.04+
- **RAM**: Minimum 8GB, Recommended 16GB
- **Storage**: 5GB free space
- **Network**: Internet connection for package downloads

### Software Prerequisites

#### Required Software
1. **.NET 9 SDK** - [Download](https://dotnet.microsoft.com/download/dotnet/9.0)
2. **Node.js 18+** - [Download](https://nodejs.org/) (LTS version recommended)
3. **npm** (included with Node.js) or **yarn**

#### Recommended Development Tools
1. **Visual Studio 2022** or **Visual Studio Code**
2. **Angular CLI** - Install globally: `npm install -g @angular/cli`
3. **Git** - For version control

## Installation Steps

### Step 1: Clone the Repository

```bash
# Clone the repository (if using Git)
git clone <repository-url>
cd svg-glb-converter

# Or download and extract the source code
```

### Step 2: Backend Setup (.NET API)

#### 2.1 Navigate to Backend Directory
```bash
cd backend/SvgToGlbConverter.Api
```

#### 2.2 Verify .NET Installation
```bash
dotnet --version
# Should display .NET 9.x.x
```

#### 2.3 Restore NuGet Packages
```bash
dotnet restore
```

#### 2.4 Build the Project
```bash
dotnet build
```

#### 2.5 Run the API (Development)
```bash
dotnet run
```

The API will start at:
- **HTTPS**: `https://localhost:7001`
- **HTTP**: `http://localhost:5000`

#### 2.6 Verify API is Running
Open browser and navigate to:
- Swagger UI: `https://localhost:7001/swagger`
- Health check: `https://localhost:7001/api/svgconverter/analyze` (should return 400 - no file provided)

### Step 3: Frontend Setup (Angular)

#### 3.1 Navigate to Frontend Directory
```bash
cd frontend/svg-glb-viewer
```

#### 3.2 Verify Node.js Installation
```bash
node --version  # Should be 18.x.x or higher
npm --version   # Should be 9.x.x or higher
```

#### 3.3 Install Angular CLI (if not installed)
```bash
npm install -g @angular/cli@18
```

#### 3.4 Install Dependencies
```bash
npm install
```

#### 3.5 Update API URL (if needed)
Edit `src/app/services/svg-converter.service.ts`:
```typescript
private readonly baseUrl = 'https://localhost:7001/api/svgconverter';
```

#### 3.6 Start Development Server
```bash
ng serve
```

The Angular app will start at:
- **URL**: `http://localhost:4200`

#### 3.7 Verify Frontend is Running
Open browser and navigate to `http://localhost:4200`. You should see the SVG to GLB Converter interface.

## Configuration

### Backend Configuration

#### appsettings.json
```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedHosts": "*",
  "FileUpload": {
    "MaxFileSizeBytes": 10485760,
    "AllowedExtensions": [".svg"],
    "UploadDirectory": "uploads"
  },
  "Cors": {
    "AllowedOrigins": ["http://localhost:4200"]
  }
}
```

#### Program.cs CORS Configuration
```csharp
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAngularApp", policy =>
    {
        policy.WithOrigins("http://localhost:4200")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});
```

### Frontend Configuration

#### Environment Settings
Edit `src/environments/environment.ts`:
```typescript
export const environment = {
  production: false,
  apiUrl: 'https://localhost:7001/api'
};
```

Edit `src/environments/environment.prod.ts`:
```typescript
export const environment = {
  production: true,
  apiUrl: 'https://your-api-domain.com/api'
};
```

## Testing the Application

### 1. Basic Functionality Test

1. **Start both servers** (API and Angular)
2. **Open browser** to `http://localhost:4200`
3. **Upload an SVG file** using drag & drop or file browser
4. **Configure conversion options** (extrusion depth, color, etc.)
5. **Click "Convert to GLB"**
6. **Verify 3D preview** appears in the viewer tab
7. **Test controls** (wireframe, lighting, rotation)
8. **Download GLB file** and verify it works in external viewers

### 2. Sample SVG Files

Create test SVG files for testing:

#### Simple Rectangle (test-rect.svg)
```xml
<?xml version="1.0" encoding="UTF-8"?>
<svg xmlns="http://www.w3.org/2000/svg" width="100" height="100" viewBox="0 0 100 100">
  <rect x="20" y="20" width="60" height="40" fill="blue"/>
</svg>
```

#### Circle with Path (test-circle.svg)
```xml
<?xml version="1.0" encoding="UTF-8"?>
<svg xmlns="http://www.w3.org/2000/svg" width="200" height="200" viewBox="0 0 200 200">
  <circle cx="100" cy="100" r="50" fill="red"/>
  <path d="M 50 50 L 150 50 L 100 150 Z" fill="green"/>
</svg>
```

### 3. API Testing with curl

```bash
# Test file conversion
curl -X POST "https://localhost:7001/api/svgconverter/convert" \
  -H "Content-Type: multipart/form-data" \
  -F "file=@test-rect.svg" \
  -F "extrusionDepth=2.0" \
  -F "materialColor=#ff0000"

# Test content conversion
curl -X POST "https://localhost:7001/api/svgconverter/convert-content" \
  -H "Content-Type: application/json" \
  -d '{
    "svgContent": "<svg>...</svg>",
    "extrusionDepth": 1.5,
    "fileName": "test.glb"
  }'
```

## Development Workflow

### 1. Code Structure
```
project-root/
├── backend/SvgToGlbConverter.Api/
│   ├── Controllers/
│   ├── Services/
│   ├── Models/
│   └── Program.cs
└── frontend/svg-glb-viewer/
    ├── src/app/
    │   ├── components/
    │   ├── services/
    │   └── models/
    └── package.json
```

### 2. Development Best Practices

#### Backend Development
```bash
# Run with hot reload
dotnet watch run

# Run tests
dotnet test

# Format code
dotnet format
```

#### Frontend Development
```bash
# Development server with live reload
ng serve

# Build for production
ng build --prod

# Run tests
ng test

# Run linting
ng lint
```

### 3. Debugging

#### Backend Debugging
- Use Visual Studio debugger
- Enable detailed logging in appsettings.json
- Use Swagger UI for API testing
- Check console output for errors

#### Frontend Debugging
- Use browser developer tools
- Enable Angular debugging: `ng.profiler.timeChangeDetection()`
- Check network tab for API calls
- Use Angular DevTools extension

## Troubleshooting

### Common Issues

#### 1. CORS Errors
**Problem**: Frontend cannot connect to backend
**Solution**: 
- Verify CORS configuration in Program.cs
- Check frontend API URL in service
- Ensure both servers are running

#### 2. File Upload Errors
**Problem**: SVG files not uploading
**Solution**:
- Check file size limits
- Verify SVG file format
- Check browser console for errors

#### 3. 3D Viewer Not Loading
**Problem**: GLB viewer shows blank screen
**Solution**:
- Check WebGL support in browser
- Verify Three.js is loading properly
- Check console for Three.js errors

#### 4. Package Installation Issues
**Problem**: npm install fails
**Solution**:
```bash
# Clear npm cache
npm cache clean --force

# Delete node_modules and reinstall
rm -rf node_modules
npm install

# Use specific Node.js version
nvm use 18
```

#### 5. .NET Build Errors
**Problem**: dotnet build fails
**Solution**:
```bash
# Clean and rebuild
dotnet clean
dotnet restore
dotnet build

# Check .NET version
dotnet --version
```

### Performance Issues

#### Large File Handling
- Increase file size limits if needed
- Monitor memory usage during conversion
- Consider implementing streaming for very large files

#### 3D Rendering Performance
- Reduce curve resolution for complex paths
- Enable mesh optimization
- Use wireframe mode for debugging

## Production Deployment

### Backend Deployment

#### 1. Build for Production
```bash
dotnet publish -c Release -o ./publish
```

#### 2. Configure Production Settings
Update appsettings.Production.json:
```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Warning"
    }
  },
  "Cors": {
    "AllowedOrigins": ["https://your-frontend-domain.com"]
  }
}
```

#### 3. Deploy to Server
- IIS on Windows
- Nginx reverse proxy on Linux
- Docker containers
- Azure App Service
- AWS Elastic Beanstalk

### Frontend Deployment

#### 1. Build for Production
```bash
ng build --configuration production
```

#### 2. Deploy Static Files
- Copy `dist/` folder to web server
- Configure routing for SPA
- Set up HTTPS
- Configure CDN (optional)

### Environment-specific Configuration

#### Development
```bash
# Backend
dotnet run --environment Development

# Frontend
ng serve
```

#### Production
```bash
# Backend
dotnet run --environment Production

# Frontend
ng build --prod && ng serve --prod
```

## Additional Resources

### Documentation Links
- [.NET 9 Documentation](https://docs.microsoft.com/en-us/dotnet/core/)
- [Angular Documentation](https://angular.io/docs)
- [Three.js Documentation](https://threejs.org/docs/)
- [SharpGLTF Documentation](https://github.com/vpenades/SharpGLTF)

### Useful Commands Reference

#### .NET Commands
```bash
dotnet new webapi          # Create new Web API project
dotnet add package         # Add NuGet package
dotnet remove package      # Remove NuGet package
dotnet ef migrations add   # Add EF migration
dotnet user-secrets set    # Set user secrets
```

#### Angular Commands
```bash
ng new <project-name>      # Create new Angular project
ng generate component      # Generate new component
ng generate service        # Generate new service
ng update                  # Update Angular packages
ng build --prod           # Production build
ng test                   # Run unit tests
ng e2e                    # Run e2e tests
```

#### npm Commands
```bash
npm install               # Install dependencies
npm update               # Update packages
npm audit                # Security audit
npm run build            # Run build script
npm start                # Start development server
```

This setup guide should get you up and running with the SVG to GLB converter application. If you encounter any issues not covered here, please check the troubleshooting section or refer to the architecture documentation for more detailed technical information.