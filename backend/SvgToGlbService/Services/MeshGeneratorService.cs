using System.Numerics;
using Microsoft.Extensions.Logging;
using SvgToGlbConverter.Api.Models;

namespace SvgToGlbConverter.Api.Services;

/// <summary>
/// Service for generating 3D meshes from SVG elements
/// </summary>
public class MeshGeneratorService : IMeshGeneratorService
{
    private readonly ILogger<MeshGeneratorService> _logger;

    public MeshGeneratorService(ILogger<MeshGeneratorService> logger)
    {
        _logger = logger;
    }

    public async Task<MeshData> GenerateMeshAsync(List<SvgElement> elements, float extrusionDepth, ConversionOptions options)
    {
        var meshData = new MeshData();
        var allVertices = new List<Vector3>();
        var allIndices = new List<int>();
        var elementColors = new List<string>(); // Track color for each element

        foreach (var element in elements)
        {
            try
            {
                _logger.LogDebug($"Processing element {element.GetType().Name} with ID: {element.Id}");
                
                // Get element color first to check if we should process it
                var elementColor = GetElementColor(element);
                
                // Only process SvgMesh_#00BFFF (blue glass) and SvgMesh_#65000B (dark red frame)
                if (elementColor != "#00BFFF" && elementColor != "#65000B")
                {
                    _logger.LogDebug($"Skipping element {element.Id} with color {elementColor} - only showing blue glass and dark red frame");
                    continue;
                }
                
                // Convert SVG element to 2D points
                var points = element.ToPoints(options.GenerateUVCoordinates ? 16 : 16);
                _logger.LogDebug($"ToPoints returned {points.Count} points for element {element.Id}");
                
                // Log the actual points for debugging
                for (int i = 0; i < points.Count; i++)
                {
                    _logger.LogDebug($"  Point {i}: ({points[i].X}, {points[i].Y})");
                }
                
                if (points.Count < 3) 
                {
                    _logger.LogWarning($"Element {element.Id} has insufficient points ({points.Count}), skipping");
                    continue;
                }

                // Apply global scaling and invert Y-coordinates to fix orientation
                var globalScaleFactor = 1.5f; // No additional scaling needed with fixed coordinate transformation
                for (int i = 0; i < points.Count; i++)
                {
                    // Invert Y-coordinate to fix orientation (SVG Y=0 is top, 3D Y=0 is bottom)
                    points[i] = new Vector2(points[i].X * globalScaleFactor, -points[i].Y * globalScaleFactor);
                }
                
                _logger.LogDebug($"Applied global scale factor {globalScaleFactor} to element {element.Id}: {points.Count} points");
                
                // Log first few scaled points for debugging
                if (points.Count > 0)
                {
                    _logger.LogDebug($"  First scaled point: ({points[0].X}, {points[0].Y})");
                    if (points.Count > 1)
                        _logger.LogDebug($"  Second scaled point: ({points[1].X}, {points[1].Y})");
                }

                // Generate 3D mesh from 2D points with appropriate depth and layering based on element type and color
                float elementDepth = element switch
                {
                    SvgText => extrusionDepth * 0.2f, // Text should be thin but visible
                    SvgLine => extrusionDepth * 0.1f, // Lines should be thin but visible
                    _ => elementColor switch
                    {
                        "#FFFFFF" or "white" => extrusionDepth * 1.0f, // White background full depth
                        "#00BFFF" => extrusionDepth * 1.0f, // Blue glass full depth
                        "#65000B" => extrusionDepth * 1.0f, // Dark red frame full depth
                        "#000000" or "black" => extrusionDepth * 1.0f, // Black elements full depth
                        "#FF0000" or "#F00" => extrusionDepth * 1.0f, // Red elements full depth
                        var color when color.Contains("url(#radialGrad") => extrusionDepth * 1.0f, // Radial gradients full depth
                        _ => extrusionDepth * 1.0f // All other elements full depth
                    }
                };
                
                // Apply Z-offset to prevent overlapping based on element type and color
                float zOffset = element switch
                {
                    SvgText => 0.0f, // Text on top
                    SvgLine => 0.0f, // Lines on top
                    _ => elementColor switch
                    {
                        "#FFFFFF" or "white" => -extrusionDepth * 0.5f, // White background behind
                        "#00BFFF" => -extrusionDepth * 0.3f, // Blue glass slightly behind
                        "#65000B" => 0.0f, // Dark red frame at front
                        "#000000" or "black" => 0.0f, // Black elements at front
                        "#FF0000" or "#F00" => 0.0f, // Red elements at front
                        var color when color.Contains("url(#radialGrad") => -extrusionDepth * 0.3f, // Radial gradients slightly behind
                        _ => 0.0f // All other elements at front
                    }
                };
                
                var (vertices, indices) = ExtrudeShape(points, elementDepth);
                _logger.LogDebug($"ExtrudeShape returned {vertices.Count} vertices, {indices.Count} indices for element {element.Id} with depth {elementDepth}");

                // Apply Z-offset to prevent overlapping
                if (zOffset != 0.0f)
                {
                    for (int i = 0; i < vertices.Count; i++)
                    {
                        vertices[i] = new Vector3(vertices[i].X, vertices[i].Y, vertices[i].Z + zOffset);
                    }
                    _logger.LogDebug($"Applied Z-offset of {zOffset} to {vertices.Count} vertices for element {element.Id}");
                }

                // Offset indices for the current mesh part
                var indexOffset = allVertices.Count;
                var offsetIndices = indices.Select(i => i + indexOffset).ToList();

                allVertices.AddRange(vertices);
                allIndices.AddRange(offsetIndices);
                
                // Store color information for this element's triangles
                var triangleCount = indices.Count / 3;
                for (int i = 0; i < triangleCount; i++)
                {
                    elementColors.Add(elementColor);
                }

                _logger.LogDebug($"Generated mesh for element {element.Id}: {vertices.Count} vertices, {indices.Count / 3} triangles, color: {elementColor}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Failed to generate mesh for element {element.Id}: {ex.Message}");
            }
        }

        meshData.Vertices = allVertices;
        meshData.Indices = allIndices;
        meshData.ElementColors = elementColors; // Store color information
        
        _logger.LogInformation($"Final mesh data: {allVertices.Count} vertices, {allIndices.Count} indices, {elementColors.Count} color entries");
        _logger.LogInformation($"Color distribution: {string.Join(", ", elementColors.GroupBy(c => c).Select(g => $"{g.Key}:{g.Count()}"))}");

        // Generate normals if requested
        if (options.GenerateNormals)
        {
            meshData.Normals = GenerateNormals(meshData.Vertices, meshData.Indices);
        }

        // Generate UV coordinates if requested
        if (options.GenerateUVCoordinates)
        {
            meshData.UVCoordinates = GenerateUVCoordinates(meshData.Vertices);
        }

        // Calculate bounding box
        meshData.BoundingBox = CalculateBoundingBox(meshData.Vertices);

        // Optimize mesh if requested
        if (options.OptimizeMesh)
        {
            meshData = OptimizeMesh(meshData);
        }

        _logger.LogInformation($"Generated mesh: {meshData.Vertices.Count} vertices, {meshData.Indices.Count / 3} triangles");

        return meshData;
    }

    public List<int> TriangulatePolygon(List<Vector2> points)
    {
        var triangles = new List<int>();

        if (points.Count < 3) return triangles;

        // Simple ear clipping triangulation
        // For production, consider using a more robust library like Triangle.NET
        var indices = Enumerable.Range(0, points.Count).ToList();

        while (indices.Count > 3)
        {
            bool earFound = false;

            for (int i = 0; i < indices.Count; i++)
            {
                int prev = indices[(i - 1 + indices.Count) % indices.Count];
                int curr = indices[i];
                int next = indices[(i + 1) % indices.Count];

                if (IsEar(points, prev, curr, next, indices))
                {
                    // Add triangle
                    triangles.Add(prev);
                    triangles.Add(curr);
                    triangles.Add(next);

                    // Remove ear vertex
                    indices.RemoveAt(i);
                    earFound = true;
                    break;
                }
            }

            if (!earFound)
            {
                // Fallback: create triangle fan from first vertex
                _logger.LogWarning("Ear clipping failed, using triangle fan");
                for (int i = 1; i < indices.Count - 1; i++)
                {
                    triangles.Add(indices[0]);
                    triangles.Add(indices[i]);
                    triangles.Add(indices[i + 1]);
                }
                break;
            }
        }

        // Add final triangle
        if (indices.Count == 3)
        {
            triangles.AddRange(indices);
        }

        return triangles;
    }

    public (List<Vector3> vertices, List<int> indices) ExtrudeShape(List<Vector2> points, float depth)
    {
        var vertices = new List<Vector3>();
        var indices = new List<int>();

        if (points.Count < 3) return (vertices, indices);

        // Create front face (Z = 0)
        var frontVertices = points.Select(p => new Vector3(p.X, p.Y, 0)).ToList();
        vertices.AddRange(frontVertices);

        // Create back face (Z = -depth)
        var backVertices = points.Select(p => new Vector3(p.X, p.Y, -depth)).ToList();
        vertices.AddRange(backVertices);

        // Triangulate front face
        var frontIndices = TriangulatePolygon(points);
        indices.AddRange(frontIndices);

        // Triangulate back face (reversed winding)
        var backTriangles = TriangulatePolygon(points);
        var backIndices = new List<int>();
        for (int i = 0; i < backTriangles.Count; i += 3)
        {
            // Reverse winding order for back face
            backIndices.Add(backTriangles[i + 2] + points.Count);
            backIndices.Add(backTriangles[i + 1] + points.Count);
            backIndices.Add(backTriangles[i] + points.Count);
        }
        indices.AddRange(backIndices);

        // Create side faces
        for (int i = 0; i < points.Count; i++)
        {
            int next = (i + 1) % points.Count;
            int frontCurrent = i;
            int frontNext = next;
            int backCurrent = i + points.Count;
            int backNext = next + points.Count;

            // Create two triangles for each side edge
            // Triangle 1
            indices.Add(frontCurrent);
            indices.Add(backCurrent);
            indices.Add(frontNext);

            // Triangle 2
            indices.Add(frontNext);
            indices.Add(backCurrent);
            indices.Add(backNext);
        }

        return (vertices, indices);
    }

    public MeshData OptimizeMesh(MeshData meshData)
    {
        var vertexMap = new Dictionary<Vector3, int>();
        var newVertices = new List<Vector3>();
        var newNormals = new List<Vector3>();
        var newUVs = new List<Vector2>();
        var newIndices = new List<int>();
        var newElementColors = new List<string>(); // Preserve color information

        // Merge duplicate vertices
        for (int i = 0; i < meshData.Vertices.Count; i++)
        {
            var vertex = meshData.Vertices[i];

            if (!vertexMap.TryGetValue(vertex, out int newIndex))
            {
                newIndex = newVertices.Count;
                vertexMap[vertex] = newIndex;
                newVertices.Add(vertex);

                if (i < meshData.Normals.Count)
                    newNormals.Add(meshData.Normals[i]);

                if (i < meshData.UVCoordinates.Count)
                    newUVs.Add(meshData.UVCoordinates[i]);
            }
        }

        // Remap indices and preserve color information
        for (int i = 0; i < meshData.Indices.Count; i += 3)
        {
            var idx1 = meshData.Indices[i];
            var idx2 = meshData.Indices[i + 1];
            var idx3 = meshData.Indices[i + 2];
            
            var vertex1 = meshData.Vertices[idx1];
            var vertex2 = meshData.Vertices[idx2];
            var vertex3 = meshData.Vertices[idx3];
            
            newIndices.Add(vertexMap[vertex1]);
            newIndices.Add(vertexMap[vertex2]);
            newIndices.Add(vertexMap[vertex3]);
            
            // Preserve color information for this triangle
            var triangleIndex = i / 3;
            if (triangleIndex < meshData.ElementColors.Count)
            {
                newElementColors.Add(meshData.ElementColors[triangleIndex]);
            }
        }

        _logger.LogInformation($"Mesh optimization: {meshData.Vertices.Count} -> {newVertices.Count} vertices");

        return new MeshData
        {
            Vertices = newVertices,
            Normals = newNormals,
            UVCoordinates = newUVs,
            Indices = newIndices,
            ElementColors = newElementColors, // Preserve color information
            BoundingBox = meshData.BoundingBox
        };
    }

    private bool IsEar(List<Vector2> points, int prev, int curr, int next, List<int> remaining)
    {
        var p1 = points[prev];
        var p2 = points[curr];
        var p3 = points[next];

        // Check if triangle is counter-clockwise (convex)
        var cross = (p2.X - p1.X) * (p3.Y - p1.Y) - (p2.Y - p1.Y) * (p3.X - p1.X);
        if (cross <= 0) return false;

        // Check if any other point is inside the triangle
        foreach (var idx in remaining)
        {
            if (idx == prev || idx == curr || idx == next) continue;
            if (IsPointInTriangle(points[idx], p1, p2, p3)) return false;
        }

        return true;
    }

    private bool IsPointInTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
    {
        var denom = (b.Y - c.Y) * (a.X - c.X) + (c.X - b.X) * (a.Y - c.Y);
        if (Math.Abs(denom) < 1e-10) return false;

        var alpha = ((b.Y - c.Y) * (p.X - c.X) + (c.X - b.X) * (p.Y - c.Y)) / denom;
        var beta = ((c.Y - a.Y) * (p.X - c.X) + (a.X - c.X) * (p.Y - c.Y)) / denom;
        var gamma = 1 - alpha - beta;

        return alpha >= 0 && beta >= 0 && gamma >= 0;
    }

    private string GetElementColor(SvgElement element)
    {
        // Determine color based on element type and attributes
        if (!string.IsNullOrEmpty(element.Fill) && element.Fill != "none" && element.Fill != "transparent")
        {
            // Handle gradient URLs
            if (element.Fill.StartsWith("url(#"))
            {
                return element.Fill; // Return the gradient URL as-is for now
            }
            return NormalizeColor(element.Fill);
        }
        
        if (!string.IsNullOrEmpty(element.Stroke) && element.Stroke != "none" && element.Stroke != "transparent")
        {
            // Handle gradient URLs
            if (element.Stroke.StartsWith("url(#"))
            {
                return element.Stroke; // Return the gradient URL as-is for now
            }
            return NormalizeColor(element.Stroke);
        }
        
        // Default colors based on element type and context
        return element switch
        {
            SvgText => "#000000", // Black for text
            SvgLine => "#FF0000", // Red for dimension lines
            SvgPolygon => "#65000B", // Dark red for frame
            SvgRectangle => "#00BFFF", // Blue for glass
            _ => "default"
        };
    }
    
    private string NormalizeColor(string color)
    {
        if (string.IsNullOrEmpty(color)) return "default";
        
        // Handle common color formats
        color = color.Trim().ToUpper();
        
        // Handle hex colors
        if (color.StartsWith("#"))
        {
            // Ensure 6-digit hex format
            if (color.Length == 4) // #RGB -> #RRGGBB
            {
                return $"#{color[1]}{color[1]}{color[2]}{color[2]}{color[3]}{color[3]}";
            }
            return color;
        }
        
        // Handle named colors
        return color switch
        {
            "RED" => "#FF0000",
            "GREEN" => "#00FF00",
            "BLUE" => "#0000FF",
            "BLACK" => "#000000",
            "WHITE" => "#FFFFFF",
            "YELLOW" => "#FFFF00",
            "CYAN" => "#00FFFF",
            "MAGENTA" => "#FF00FF",
            "GRAY" or "GREY" => "#808080",
            "DARKRED" => "#8B0000",
            "DARKBLUE" => "#00008B",
            "DARKGREEN" => "#006400",
            "LIGHTBLUE" => "#ADD8E6",
            "LIGHTGRAY" or "LIGHTGREY" => "#D3D3D3",
            "POWDERBLUE" => "#B0E0E6",
            _ => color // Return as-is if not recognized
        };
    }

    private List<Vector2> ApplyTransform(List<Vector2> points, Matrix3x2 transform)
    {
        if (transform == Matrix3x2.Identity) return points;

        return points.Select(p => Vector2.Transform(p, transform)).ToList();
    }

    private List<Vector3> GenerateNormals(List<Vector3> vertices, List<int> indices)
    {
        var normals = new Vector3[vertices.Count];

        // Calculate face normals and accumulate at vertices
        for (int i = 0; i < indices.Count; i += 3)
        {
            var v1 = vertices[indices[i]];
            var v2 = vertices[indices[i + 1]];
            var v3 = vertices[indices[i + 2]];

            var normal = Vector3.Normalize(Vector3.Cross(v2 - v1, v3 - v1));

            normals[indices[i]] += normal;
            normals[indices[i + 1]] += normal;
            normals[indices[i + 2]] += normal;
        }

        // Normalize accumulated normals
        for (int i = 0; i < normals.Length; i++)
        {
            normals[i] = Vector3.Normalize(normals[i]);
        }

        return normals.ToList();
    }

    private List<Vector2> GenerateUVCoordinates(List<Vector3> vertices)
    {
        if (vertices.Count == 0) return new List<Vector2>();

        // Simple planar UV mapping
        var minX = vertices.Min(v => v.X);
        var maxX = vertices.Max(v => v.X);
        var minY = vertices.Min(v => v.Y);
        var maxY = vertices.Max(v => v.Y);

        var width = maxX - minX;
        var height = maxY - minY;

        if (width == 0) width = 1;
        if (height == 0) height = 1;

        return vertices.Select(v => new Vector2(
            (v.X - minX) / width,
            (v.Y - minY) / height
        )).ToList();
    }

    private BoundingBox CalculateBoundingBox(List<Vector3> vertices)
    {
        if (vertices.Count == 0) return new BoundingBox();

        var minX = vertices.Min(v => v.X);
        var maxX = vertices.Max(v => v.X);
        var minY = vertices.Min(v => v.Y);
        var maxY = vertices.Max(v => v.Y);
        var minZ = vertices.Min(v => v.Z);
        var maxZ = vertices.Max(v => v.Z);

        return new BoundingBox
        {
            MinX = minX, MaxX = maxX,
            MinY = minY, MaxY = maxY,
            MinZ = minZ, MaxZ = maxZ
        };
    }
}