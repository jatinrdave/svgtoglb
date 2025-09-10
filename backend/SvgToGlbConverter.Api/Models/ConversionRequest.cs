namespace SvgToGlbConverter.Api.Models;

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
    /// Glass color in hex format (e.g., "#00BFFF")
    /// </summary>
    public string? GlassColor { get; set; }

    /// <summary>
    /// Frame color in hex format (e.g., "#65000B")
    /// </summary>
    public string? FrameColor { get; set; }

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
}