# Create service interfaces

# 1. ISvgParserService.cs
isvg_parser_content = '''using SvgToGlbConverter.Api.Models;

namespace SvgToGlbConverter.Api.Services;

/// <summary>
/// Service interface for parsing SVG files
/// </summary>
public interface ISvgParserService
{
    /// <summary>
    /// Parse SVG content and extract drawable elements
    /// </summary>
    /// <param name="svgContent">SVG file content as string</param>
    /// <returns>List of parsed SVG elements</returns>
    Task<List<SvgElement>> ParseSvgAsync(string svgContent);
    
    /// <summary>
    /// Validate SVG content format
    /// </summary>
    /// <param name="svgContent">SVG content to validate</param>
    /// <returns>True if valid SVG format</returns>
    bool IsValidSvg(string svgContent);
    
    /// <summary>
    /// Extract viewBox and dimensions from SVG
    /// </summary>
    /// <param name="svgContent">SVG content</param>
    /// <returns>SVG dimensions and viewBox info</returns>
    Task<SvgDimensions> GetSvgDimensionsAsync(string svgContent);
}

/// <summary>
/// SVG dimensions and viewBox information
/// </summary>
public class SvgDimensions
{
    public float Width { get; set; }
    public float Height { get; set; }
    public float ViewBoxX { get; set; }
    public float ViewBoxY { get; set; }
    public float ViewBoxWidth { get; set; }
    public float ViewBoxHeight { get; set; }
    public bool HasViewBox { get; set; }
}'''

with open('ISvgParserService.cs', 'w') as f:
    f.write(isvg_parser_content)

# 2. IMeshGeneratorService.cs
imesh_generator_content = '''using System.Numerics;
using SvgToGlbConverter.Api.Models;

namespace SvgToGlbConverter.Api.Services;

/// <summary>
/// Service interface for generating 3D meshes from 2D shapes
/// </summary>
public interface IMeshGeneratorService
{
    /// <summary>
    /// Generate 3D mesh from SVG elements
    /// </summary>
    /// <param name="elements">List of SVG elements</param>
    /// <param name="extrusionDepth">Depth of extrusion</param>
    /// <param name="options">Conversion options</param>
    /// <returns>Generated mesh data</returns>
    Task<MeshData> GenerateMeshAsync(List<SvgElement> elements, float extrusionDepth, ConversionOptions options);
    
    /// <summary>
    /// Triangulate 2D polygon using Delaunay triangulation
    /// </summary>
    /// <param name="points">2D points forming the polygon</param>
    /// <returns>Triangle indices</returns>
    List<int> TriangulatePolygon(List<Vector2> points);
    
    /// <summary>
    /// Extrude 2D shape to 3D
    /// </summary>
    /// <param name="points">2D points</param>
    /// <param name="depth">Extrusion depth</param>
    /// <returns>3D mesh vertices and indices</returns>
    (List<Vector3> vertices, List<int> indices) ExtrudeShape(List<Vector2> points, float depth);
    
    /// <summary>
    /// Optimize mesh by merging duplicate vertices
    /// </summary>
    /// <param name="meshData">Input mesh data</param>
    /// <returns>Optimized mesh data</returns>
    MeshData OptimizeMesh(MeshData meshData);
}

/// <summary>
/// Mesh data structure
/// </summary>
public class MeshData
{
    public List<Vector3> Vertices { get; set; } = new List<Vector3>();
    public List<Vector3> Normals { get; set; } = new List<Vector3>();
    public List<Vector2> UVCoordinates { get; set; } = new List<Vector2>();
    public List<int> Indices { get; set; } = new List<int>();
    public BoundingBox BoundingBox { get; set; } = new BoundingBox();
}'''

with open('IMeshGeneratorService.cs', 'w') as f:
    f.write(imesh_generator_content)

# 3. IGlbExporterService.cs
iglb_exporter_content = '''using SvgToGlbConverter.Api.Models;
using SvgToGlbConverter.Api.Services;

namespace SvgToGlbConverter.Api.Services;

/// <summary>
/// Service interface for exporting meshes to GLB format
/// </summary>
public interface IGlbExporterService
{
    /// <summary>
    /// Export mesh data to GLB format
    /// </summary>
    /// <param name="meshData">3D mesh data</param>
    /// <param name="fileName">Output file name</param>
    /// <param name="materialColor">Optional material color</param>
    /// <returns>GLB file as byte array</returns>
    Task<byte[]> ExportToGlbAsync(MeshData meshData, string fileName, string? materialColor = null);
    
    /// <summary>
    /// Create basic material for the mesh
    /// </summary>
    /// <param name="color">Material color in hex format</param>
    /// <returns>Material configuration</returns>
    MaterialConfig CreateMaterial(string? color = null);
    
    /// <summary>
    /// Validate mesh data before export
    /// </summary>
    /// <param name="meshData">Mesh data to validate</param>
    /// <returns>Validation result</returns>
    ValidationResult ValidateMeshData(MeshData meshData);
}

/// <summary>
/// Material configuration
/// </summary>
public class MaterialConfig
{
    public Vector3 BaseColor { get; set; } = new Vector3(0.8f, 0.8f, 0.8f);
    public float Metallic { get; set; } = 0.0f;
    public float Roughness { get; set; } = 0.5f;
    public string Name { get; set; } = "DefaultMaterial";
}

/// <summary>
/// Validation result
/// </summary>
public class ValidationResult
{
    public bool IsValid { get; set; }
    public List<string> Errors { get; set; } = new List<string>();
    public List<string> Warnings { get; set; } = new List<string>();
}'''

with open('IGlbExporterService.cs', 'w') as f:
    f.write(iglb_exporter_content)

print("✅ Service interfaces created:")
print("- ISvgParserService.cs")
print("- IMeshGeneratorService.cs") 
print("- IGlbExporterService.cs")