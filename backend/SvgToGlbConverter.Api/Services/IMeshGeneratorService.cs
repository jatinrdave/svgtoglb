using System.Numerics;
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
    /// <param name="zOffset">Z-axis offset for layering</param>
    /// <returns>3D mesh vertices and indices</returns>
    (List<Vector3> vertices, List<int> indices) ExtrudeShape(List<Vector2> points, float depth, float zOffset = 0.0f);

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
    public List<string> ElementColors { get; set; } = new List<string>();
    public List<string> ElementIds { get; set; } = new List<string>(); // Track element ID for each triangle
    public List<string> ElementLayers { get; set; } = new List<string>(); // Track layer classification (Frame, Glass, Sash, etc.)
    public BoundingBox BoundingBox { get; set; } = new BoundingBox();
}