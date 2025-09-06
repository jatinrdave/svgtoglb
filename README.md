# SVG to GLB Converter

A complete full-stack application that converts 2D SVG files into 3D GLB models with real-time preview. Built with **ASP.NET Core** backend and **Angular** frontend using **Three.js** for 3D visualization.

## 🌟 Features

### Backend (.NET 9 API)
- **SVG Parser**: Parse SVG XML and extract drawable elements (paths, rectangles, circles, ellipses)
- **2D to 3D Conversion**: Extrude 2D shapes with configurable depth
- **Mesh Generation**: Triangulation using ear clipping algorithm
- **GLB Export**: Generate binary glTF files using SharpGLTF library
- **RESTful API**: File upload, content conversion, and analysis endpoints

### Frontend (Angular 18)
- **Drag & Drop Upload**: Modern file upload interface with validation
- **Real-time Preview**: 3D model viewer with orbit controls
- **Conversion Options**: Adjustable extrusion depth, material color, curve resolution
- **Interactive Viewer**: Wireframe mode, lighting controls, auto-rotation
- **Responsive Design**: Mobile-friendly interface with Material Design

### 3D Features
- **Mesh Optimization**: Vertex merging and normal generation
- **Material Support**: Configurable colors and PBR materials
- **Lighting System**: Ambient and directional lights with controls
- **Camera Controls**: Orbit, zoom, pan with auto-fit
- **Export Options**: Download GLB files and screenshots

## 🚀 Quick Start

### Prerequisites
- .NET 9 SDK
- Node.js 18+ and npm
- Visual Studio or VS Code

### Backend Setup
```bash
cd backend/SvgToGlbConverter.Api
dotnet restore
dotnet run
```

The API will start at `https://localhost:7001`

### Frontend Setup
```bash
cd frontend/svg-glb-viewer
npm install
ng serve
```

The Angular app will start at `http://localhost:4200`

## 📁 Project Structure

```
├── backend/
│   └── SvgToGlbConverter.Api/
│       ├── Controllers/SvgConverterController.cs
│       ├── Services/
│       │   ├── SvgParserService.cs
│       │   ├── MeshGeneratorService.cs
│       │   └── GlbExporterService.cs
│       ├── Models/
│       │   ├── SvgElement.cs
│       │   ├── SvgPath.cs
│       │   └── ConversionRequest.cs
│       └── Program.cs
├── frontend/
│   └── svg-glb-viewer/
│       ├── src/app/
│       │   ├── components/
│       │   │   ├── file-upload/
│       │   │   └── glb-viewer/
│       │   ├── services/svg-converter.service.ts
│       │   └── models/conversion-response.model.ts
│       └── package.json
└── README.md
```

## 🔧 API Endpoints

### Convert SVG File
```http
POST /api/svgconverter/convert
Content-Type: multipart/form-data

Parameters:
- file: SVG file
- extrusionDepth: float (default: 1.0)
- curveResolution: int (default: 10)
- materialColor: string (hex color)
- scale: float (default: 1.0)
```

### Convert SVG Content
```http
POST /api/svgconverter/convert-content
Content-Type: application/json

{
  "svgContent": "string",
  "extrusionDepth": 1.0,
  "curveResolution": 10,
  "materialColor": "#808080",
  "fileName": "model.glb"
}
```

### Analyze SVG File
```http
POST /api/svgconverter/analyze
Content-Type: multipart/form-data

Parameters:
- file: SVG file
```

## 🎨 Supported SVG Elements

- **Paths**: Full support for path commands (M, L, C, Q, A, Z)
- **Basic Shapes**: Rectangle, Circle, Ellipse
- **Transformations**: Translation, rotation, scaling (basic support)
- **Styling**: Fill colors, stroke properties

## 🔄 Conversion Process

1. **SVG Parsing**: Extract drawable elements from SVG XML
2. **Path Processing**: Convert paths to 2D point arrays
3. **Triangulation**: Generate triangle meshes using ear clipping
4. **Extrusion**: Create 3D geometry by extruding 2D shapes
5. **Mesh Optimization**: Merge duplicate vertices, generate normals
6. **GLB Export**: Package into binary glTF format

## 🛠️ Technology Stack

### Backend
- **ASP.NET Core 9**: Web API framework
- **SharpGLTF**: GLB file generation
- **System.Xml**: SVG parsing
- **System.Numerics**: 3D math operations

### Frontend
- **Angular 18**: Frontend framework
- **Three.js**: 3D graphics and GLB loading
- **Angular Material**: UI components
- **RxJS**: Reactive programming

## 📝 Usage Examples

### Basic Conversion
```typescript
// Upload and convert SVG file
const options = {
  extrusionDepth: 2.0,
  materialColor: '#ff0000',
  curveResolution: 20
};

svgConverter.convertSvgToGlb(file, options).subscribe(response => {
  console.log('Conversion completed:', response);
});
```

### 3D Viewer Integration
```html
<app-glb-viewer 
  [conversionResponse]="response"
  [showControls]="true">
</app-glb-viewer>
```

## 🎛️ Configuration Options

### Conversion Settings
- **Extrusion Depth**: How thick the 3D model should be (0.1 - 10.0)
- **Curve Resolution**: Number of segments for curved paths (3 - 50)
- **Material Color**: Hex color code for the 3D model
- **Scale Factor**: Overall size multiplier (0.1 - 10.0)

### Viewer Settings
- **Wireframe Mode**: Toggle wireframe display
- **Auto Rotation**: Automatic model rotation
- **Lighting Controls**: Ambient and directional light intensity
- **Background Color**: Viewer background customization

## 🧪 Testing

### Backend Tests
```bash
cd backend/SvgToGlbConverter.Api
dotnet test
```

### Frontend Tests
```bash
cd frontend/svg-glb-viewer
npm test
```

## 🚀 Deployment

### Backend Deployment
Build and deploy the ASP.NET Core API:
```bash
dotnet publish -c Release -o ./publish
```

### Frontend Deployment
Build the Angular application:
```bash
ng build --prod
```

## 📚 Documentation

- [API Documentation](./ARCHITECTURE.md)
- [Setup Guide](./SETUP_GUIDE.md)
- [Three.js GLTFLoader](https://threejs.org/docs/#examples/en/loaders/GLTFLoader)
- [SharpGLTF Documentation](https://github.com/vpenades/SharpGLTF)

## 🤝 Contributing

1. Fork the repository
2. Create a feature branch
3. Commit your changes
4. Push to the branch
5. Open a pull request

## 📄 License

This project is licensed under the MIT License.

## 🙏 Acknowledgments

- [Three.js](https://threejs.org/) - 3D graphics library
- [SharpGLTF](https://github.com/vpenades/SharpGLTF) - .NET glTF library
- [Angular Material](https://material.angular.io/) - UI components
- [SVG Specification](https://www.w3.org/TR/SVG2/) - SVG standards

---

Built with ❤️ using ASP.NET Core, Angular, and Three.js