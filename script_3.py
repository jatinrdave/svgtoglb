# Create request/response models

# 1. ConversionRequest.cs
conversion_request_content = '''namespace SvgToGlbConverter.Api.Models;

/// <summary>
/// Request model for SVG to GLB conversion
/// </summary>
public class ConversionRequest
{
    /// <summary>
    /// The SVG file content as a string
    /// </summary>
    public string SvgContent { get; set; } = string.Empty;
    
    /// <summary>
    /// Extrusion depth for 2D to 3D conversion (in units)
    /// </summary>
    public float ExtrusionDepth { get; set; } = 1.0f;
    
    /// <summary>
    /// Resolution for curve tessellation (higher = smoother curves)
    /// </summary>
    public int CurveResolution { get; set; } = 10;
    
    /// <summary>
    /// Whether to generate back faces for the extruded geometry
    /// </summary>
    public bool GenerateBackFaces { get; set; } = true;
    
    /// <summary>
    /// Whether to generate side faces for the extrusion
    /// </summary>
    public bool GenerateSideFaces { get; set; } = true;
    
    /// <summary>
    /// Scale factor for the SVG coordinates
    /// </summary>
    public float Scale { get; set; } = 1.0f;
    
    /// <summary>
    /// Optional material color in hex format (e.g., "#FF0000")
    /// </summary>
    public string? MaterialColor { get; set; }
    
    /// <summary>
    /// File name for the generated GLB file
    /// </summary>
    public string FileName { get; set; } = "converted_model.glb";
}

/// <summary>
/// Conversion options for advanced users
/// </summary>
public class ConversionOptions
{
    public bool OptimizeMesh { get; set; } = true;
    public bool GenerateNormals { get; set; } = true;
    public bool GenerateUVCoordinates { get; set; } = true;
    public float SimplificationTolerance { get; set; } = 0.01f;
}'''

with open('ConversionRequest.cs', 'w') as f:
    f.write(conversion_request_content)

# 2. ConversionResponse.cs
conversion_response_content = '''namespace SvgToGlbConverter.Api.Models;

/// <summary>
/// Response model for SVG to GLB conversion
/// </summary>
public class ConversionResponse
{
    /// <summary>
    /// Whether the conversion was successful
    /// </summary>
    public bool Success { get; set; }
    
    /// <summary>
    /// Error message if conversion failed
    /// </summary>
    public string? ErrorMessage { get; set; }
    
    /// <summary>
    /// Base64 encoded GLB file data
    /// </summary>
    public string? GlbData { get; set; }
    
    /// <summary>
    /// File name of the generated GLB file
    /// </summary>
    public string FileName { get; set; } = string.Empty;
    
    /// <summary>
    /// Size of the GLB file in bytes
    /// </summary>
    public long FileSize { get; set; }
    
    /// <summary>
    /// Conversion statistics
    /// </summary>
    public ConversionStats Stats { get; set; } = new ConversionStats();
    
    /// <summary>
    /// Processing time in milliseconds
    /// </summary>
    public long ProcessingTimeMs { get; set; }
}

/// <summary>
/// Statistics about the conversion process
/// </summary>
public class ConversionStats
{
    /// <summary>
    /// Number of SVG elements processed
    /// </summary>
    public int ElementsProcessed { get; set; }
    
    /// <summary>
    /// Number of vertices in the final mesh
    /// </summary>
    public int VertexCount { get; set; }
    
    /// <summary>
    /// Number of triangles in the final mesh
    /// </summary>
    public int TriangleCount { get; set; }
    
    /// <summary>
    /// Number of path commands processed
    /// </summary>
    public int PathCommandsProcessed { get; set; }
    
    /// <summary>
    /// Bounding box of the generated model
    /// </summary>
    public BoundingBox BoundingBox { get; set; } = new BoundingBox();
}

/// <summary>
/// 3D Bounding box information
/// </summary>
public class BoundingBox
{
    public float MinX { get; set; }
    public float MinY { get; set; }
    public float MinZ { get; set; }
    public float MaxX { get; set; }
    public float MaxY { get; set; }
    public float MaxZ { get; set; }
    
    public float Width => MaxX - MinX;
    public float Height => MaxY - MinY;
    public float Depth => MaxZ - MinZ;
}'''

with open('ConversionResponse.cs', 'w') as f:
    f.write(conversion_response_content)

print("✅ Request/Response models created:")
print("- ConversionRequest.cs")
print("- ConversionResponse.cs")