namespace SvgToGlbConverter.Api.Models;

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
}