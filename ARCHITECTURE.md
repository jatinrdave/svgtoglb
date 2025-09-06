# Architecture Documentation

## System Overview

The SVG to GLB converter is a full-stack application designed with clean architecture principles, separating concerns between the presentation layer (Angular), API layer (ASP.NET Core), and business logic layers.

## Backend Architecture

### Clean Architecture Layers

```
┌─────────────────────────────┐
│    Controllers Layer        │  ← HTTP endpoints, request/response handling
├─────────────────────────────┤
│    Services Layer           │  ← Business logic implementation
├─────────────────────────────┤
│    Models Layer             │  ← Data structures and entities
└─────────────────────────────┘
```

### Service Architecture

#### 1. SVG Parser Service (`ISvgParserService`)
**Responsibility**: Parse SVG XML content and extract drawable elements

```csharp
public interface ISvgParserService
{
    Task<List<SvgElement>> ParseSvgAsync(string svgContent);
    bool IsValidSvg(string svgContent);
    Task<SvgDimensions> GetSvgDimensionsAsync(string svgContent);
}
```

**Key Features**:
- XML parsing using `System.Xml.Linq`
- Support for basic shapes (rect, circle, ellipse) and paths
- Transform matrix handling
- Recursive element processing for groups
- Validation and error handling

**Supported SVG Elements**:
- `<rect>` with rounded corners support
- `<circle>` and `<ellipse>`
- `<path>` with full command support (M, L, C, Q, A, Z)
- `<g>` groups with transforms
- Basic styling (fill, stroke, stroke-width)

#### 2. Mesh Generator Service (`IMeshGeneratorService`)
**Responsibility**: Convert 2D SVG elements into 3D mesh geometry

```csharp
public interface IMeshGeneratorService
{
    Task<MeshData> GenerateMeshAsync(List<SvgElement> elements, float extrusionDepth, ConversionOptions options);
    List<int> TriangulatePolygon(List<Vector2> points);
    (List<Vector3> vertices, List<int> indices) ExtrudeShape(List<Vector2> points, float depth);
    MeshData OptimizeMesh(MeshData meshData);
}
```

**Process Flow**:
1. **Point Generation**: Convert SVG elements to 2D point arrays
2. **Triangulation**: Use ear clipping algorithm for polygon triangulation
3. **Extrusion**: Create 3D vertices by duplicating 2D points at different Z levels
4. **Face Generation**: Create front face, back face, and side faces
5. **Normal Calculation**: Generate vertex normals for lighting
6. **UV Mapping**: Create texture coordinates
7. **Optimization**: Merge duplicate vertices and optimize indices

**Triangulation Algorithm**:
- Ear clipping for simple polygons
- Handles concave shapes
- Fallback to triangle fan for complex cases
- Robust error handling

#### 3. GLB Exporter Service (`IGlbExporterService`)
**Responsibility**: Export mesh data to GLB format using SharpGLTF

```csharp
public interface IGlbExporterService
{
    Task<byte[]> ExportToGlbAsync(MeshData meshData, string fileName, string? materialColor = null);
    MaterialConfig CreateMaterial(string? color = null);
    ValidationResult ValidateMeshData(MeshData meshData);
}
```

**Export Process**:
1. **Mesh Validation**: Check vertex/index integrity
2. **Scene Building**: Create glTF scene with SharpGLTF
3. **Material Creation**: Generate PBR materials with color support
4. **Geometry Assembly**: Build mesh primitives with vertices and indices
5. **Binary Export**: Generate GLB binary format
6. **Metadata**: Add generation info and timestamps

### Data Models

#### Core SVG Models
```csharp
public abstract class SvgElement
{
    public string Id { get; set; }
    public string Fill { get; set; }
    public string Stroke { get; set; }
    public Matrix3x2 Transform { get; set; }
    public abstract List<Vector2> ToPoints(int resolution = 10);
}

public class SvgPath : SvgElement
{
    public string PathData { get; set; }
    // Path command parsing and Bezier curve generation
}
```

#### Mesh Data Structure
```csharp
public class MeshData
{
    public List<Vector3> Vertices { get; set; }
    public List<Vector3> Normals { get; set; }
    public List<Vector2> UVCoordinates { get; set; }
    public List<int> Indices { get; set; }
    public BoundingBox BoundingBox { get; set; }
}
```

### API Design

#### RESTful Endpoints
```
POST /api/svgconverter/convert          - Convert SVG file to GLB
POST /api/svgconverter/convert-content  - Convert SVG content string
POST /api/svgconverter/analyze          - Analyze SVG file
```

#### Request/Response Models
- Consistent error handling with structured responses
- Progress tracking for long-running operations
- Detailed conversion statistics
- Base64 encoding for binary GLB data

## Frontend Architecture

### Angular Component Structure

```
┌─────────────────────────┐
│    App Component        │  ← Root component, routing
├─────────────────────────┤
│  File Upload Component  │  ← Drag & drop, validation
├─────────────────────────┤
│   GLB Viewer Component  │  ← Three.js integration
├─────────────────────────┤
│   Converter Service     │  ← API communication
└─────────────────────────┘
```

### Service Layer

#### SVG Converter Service
**Responsibility**: Handle API communication and file operations

```typescript
export class SvgConverterService {
    convertSvgToGlb(file: File, options: ConversionOptions): Observable<ConversionResponse>
    analyzeSvgFile(file: File): Observable<SvgAnalysis>
    downloadGlbFile(glbData: string, fileName: string): void
    validateSvgFile(file: File): Promise<ValidationResult>
}
```

**Features**:
- HTTP client wrapper with error handling
- File validation and size limits
- Progress tracking with observables
- Base64 to Blob conversion utilities
- Download functionality

### Component Architecture

#### File Upload Component
**Responsibilities**:
- Drag & drop file handling
- File validation and preview
- Conversion options UI
- Progress tracking
- Error/success notifications

**Key Features**:
- Multi-format file support
- Real-time validation
- Responsive design
- Material Design components
- Accessibility compliance

#### GLB Viewer Component
**Responsibilities**:
- Three.js scene management
- GLB model loading and display
- Interactive controls
- Lighting and camera management

**Three.js Integration**:
```typescript
export class GlbViewerComponent {
    private scene: THREE.Scene;
    private camera: THREE.PerspectiveCamera;
    private renderer: THREE.WebGLRenderer;
    private controls: OrbitControls;
    private loader: GLTFLoader;
}
```

**Features**:
- Orbit controls for navigation
- Lighting system with adjustable parameters
- Wireframe toggle
- Auto-rotation
- Screenshot capture
- Model statistics display
- Responsive viewport

## Data Flow

### Conversion Process

```mermaid
sequenceDiagram
    participant U as User
    participant F as Frontend
    participant A as API
    participant S as Services
    
    U->>F: Upload SVG file
    F->>F: Validate file
    F->>A: POST /convert with FormData
    A->>S: SVGParserService.ParseSvgAsync()
    S->>S: Parse XML, extract elements
    A->>S: MeshGeneratorService.GenerateMeshAsync()
    S->>S: Generate triangles, extrude
    A->>S: GlbExporterService.ExportToGlbAsync()
    S->>S: Create GLB binary
    A->>F: Return base64 GLB data
    F->>F: Create Blob, load in viewer
    F->>U: Display 3D model
```

### Error Handling Strategy

#### Backend Error Handling
```csharp
public class ConversionResponse
{
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public ConversionStats Stats { get; set; }
}
```

#### Frontend Error Handling
- Centralized error handling in services
- User-friendly error messages
- Retry mechanisms for network errors
- Graceful degradation

## Performance Considerations

### Backend Optimizations
- **Async/await** patterns throughout
- **Memory management** for large files
- **Mesh optimization** to reduce vertex count
- **Lazy loading** of heavy dependencies
- **Response compression** for large GLB files

### Frontend Optimizations
- **Lazy loading** of 3D components
- **Change detection** optimization
- **Three.js performance** best practices
- **File streaming** for large uploads
- **Caching** of converted models

## Security Considerations

### Input Validation
- File type validation
- File size limits (10MB default)
- SVG content sanitization
- Path traversal prevention

### API Security
- CORS configuration
- Request size limits
- Rate limiting (recommended)
- Input sanitization

### Frontend Security
- XSS prevention
- File type validation
- Secure blob handling
- CSP headers support

## Scalability Architecture

### Horizontal Scaling
- Stateless API design
- External storage for large files
- Load balancer compatibility
- Container deployment ready

### Vertical Scaling
- Configurable resource limits
- Memory pooling
- Parallel processing potential
- Caching strategies

## Deployment Architecture

### Development Environment
```
Frontend (ng serve) → Backend (.NET run) → Local Storage
     ↓                     ↓
   Port 4200            Port 7001
```

### Production Environment
```
Load Balancer → Frontend (nginx) → Backend (IIS/Kestrel) → File Storage
                     ↓                      ↓
                 Static Files          Database (optional)
```

## Technology Dependencies

### Backend Dependencies
```xml
<PackageReference Include="SharpGLTF.Core" Version="1.0.5" />
<PackageReference Include="SharpGLTF.Toolkit" Version="1.0.5" />
<PackageReference Include="System.Text.Json" Version="9.0.0" />
<PackageReference Include="Microsoft.Extensions.Logging" Version="9.0.0" />
```

### Frontend Dependencies
```json
{
  "@angular/core": "^18.0.0",
  "@angular/material": "^18.0.0",
  "three": "^0.160.0",
  "@types/three": "^0.160.0"
}
```

## Testing Strategy

### Backend Testing
- Unit tests for each service
- Integration tests for API endpoints
- Mock implementations for external dependencies
- Performance testing for large files

### Frontend Testing
- Component unit tests with Angular Testing Utilities
- Service testing with HTTP mocks
- E2E testing with Protractor/Cypress
- Visual regression testing

## Monitoring and Logging

### Backend Monitoring
- Structured logging with Serilog
- Performance counters
- Exception tracking
- Request/response logging

### Frontend Monitoring
- Error tracking with Angular ErrorHandler
- Performance monitoring
- User interaction analytics
- Console logging in development

This architecture provides a solid foundation for scalable, maintainable, and performant SVG to GLB conversion with modern web technologies.