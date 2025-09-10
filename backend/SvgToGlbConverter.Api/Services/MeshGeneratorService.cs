using System.Numerics;
using SvgToGlbConverter.Api.Models;

namespace SvgToGlbConverter.Api.Services;

/// <summary>
/// Service for generating 3D meshes from SVG elements
/// </summary>
public class MeshGeneratorService : IMeshGeneratorService
{
    private readonly ILogger<MeshGeneratorService> _logger;
    private readonly ISvgParserService _svgParser;

    public MeshGeneratorService(ILogger<MeshGeneratorService> logger, ISvgParserService svgParser)
    {
        _logger = logger;
        _svgParser = svgParser;
    }

    public async Task<MeshData> GenerateMeshAsync(List<SvgElement> elements, float extrusionDepth, ConversionOptions options, string? glassColor = null, string? frameColor = null)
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
                
                // Process both fill and stroke as separate meshes
                var hasFill = !string.IsNullOrEmpty(element.Fill) && element.Fill != "none" && element.Fill != "transparent" && element.FillOpacity > 0;
                var hasStroke = !string.IsNullOrEmpty(element.Stroke) && element.Stroke != "none" && element.Stroke != "transparent" && element.StrokeOpacity > 0;
                
                // FORCE stroke/fill separation for testing - if element has any fill or stroke, process both
                if (hasFill || hasStroke)
                {
                    hasFill = true;  // Force fill processing
                    hasStroke = true; // Force stroke processing
                    _logger.LogInformation($"FORCING stroke/fill separation for element {element.Id}");
                }
                
                _logger.LogInformation($"Processing element {element.Id} - Type: {element.GetType().Name}, Fill: {element.Fill} (opacity: {element.FillOpacity}), Stroke: {element.Stroke} (opacity: {element.StrokeOpacity}), HasFill: {hasFill}, HasStroke: {hasStroke}");
                
                // Debug: Log the decision path
                if (hasFill || hasStroke)
                {
                    _logger.LogInformation($"Element {element.Id} will use STROKE/FILL SEPARATION logic");
                }
                else
                {
                    _logger.LogInformation($"Element {element.Id} will use FALLBACK logic (no fill or stroke)");
                }
                
                // Process FILL mesh if present
                if (hasFill)
                {
                    var fillColor = GetElementColor(element, glassColor, frameColor, useStroke: false, _svgParser.GetGradientDefinitions());
                    _logger.LogInformation($"Processing FILL for element {element.Id} with color {fillColor} (original fill: {element.Fill}, frameColor: {frameColor})");
                    
                    if (!ShouldSkipElement(element, fillColor, glassColor, frameColor))
                    {
                        _logger.LogInformation($"KEEPING FILL mesh for element {element.Id} with color {fillColor}");
                        
                        // Convert SVG element to 2D points for fill
                        var fillPoints = element.ToPoints(options.GenerateUVCoordinates ? 16 : 16);
                        ProcessElementMesh(fillPoints, fillColor, element.Id + "_Fill", allVertices, allIndices, elementColors, options, extrusionDepth, zOffset: 0.0f);
                    }
                    else
                    {
                        _logger.LogInformation($"SKIPPING FILL mesh for element {element.Id} with color {fillColor}");
                    }
                }
                
                // Process STROKE mesh if present
                if (hasStroke)
                {
                    var strokeColor = GetElementColor(element, glassColor, frameColor, useStroke: true, _svgParser.GetGradientDefinitions());
                    _logger.LogInformation($"Processing STROKE for element {element.Id} with color {strokeColor} (original stroke: {element.Stroke}, frameColor: {frameColor})");
                    
                    if (!ShouldSkipElement(element, strokeColor, glassColor, frameColor))
                    {
                        _logger.LogInformation($"KEEPING STROKE mesh for element {element.Id} with color {strokeColor}");
                        
                        // Convert SVG element to 2D points for stroke (outline)
                        var strokePoints = element.ToStrokePoints(options.GenerateUVCoordinates ? 16 : 16);
                        // Use minimal extrusion depth for stroke elements to make them thin
                        var strokeExtrusionDepth = Math.Min(extrusionDepth * 0.1f, 0.5f);
                        ProcessElementMesh(strokePoints, strokeColor, element.Id + "_Stroke", allVertices, allIndices, elementColors, options, strokeExtrusionDepth, zOffset: 0.01f);
                    }
                    else
                    {
                        _logger.LogInformation($"SKIPPING STROKE mesh for element {element.Id} with color {strokeColor}");
                    }
                }
                
                // If neither fill nor stroke, process as before (fallback)
                if (!hasFill && !hasStroke)
                {
                    var elementColor = GetElementColor(element, glassColor, frameColor, false, _svgParser.GetGradientDefinitions());
                    _logger.LogInformation($"Processing element {element.Id} - Type: {element.GetType().Name}, Color: {elementColor}, Fill: {element.Fill}, Stroke: {element.Stroke}");
                    
                    if (!ShouldSkipElement(element, elementColor, glassColor, frameColor))
                    {
                        _logger.LogInformation($"KEEPING element {element.Id} with color {elementColor}");
                        
                        // Convert SVG element to 2D points
                        var points = element.ToPoints(options.GenerateUVCoordinates ? 16 : 16);
                        ProcessElementMesh(points, elementColor, element.Id, allVertices, allIndices, elementColors, options, extrusionDepth, zOffset: 0.0f);
                    }
                    else
                    {
                        _logger.LogInformation($"SKIPPING element {element.Id} with color {elementColor} - filtered out by smart filtering");
                    }
                }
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

    private void ProcessElementMesh(List<Vector2> points, string color, string elementId, List<Vector3> allVertices, List<int> allIndices, List<string> elementColors, ConversionOptions options, float extrusionDepth, float zOffset = 0.0f)
    {
        if (points.Count < 3)
        {
            _logger.LogWarning($"Element {elementId} has insufficient points ({points.Count}), skipping");
            return;
        }

        _logger.LogDebug($"Processing mesh for {elementId} with {points.Count} points, color: {color}");

        // Apply global scaling and invert Y-coordinates to fix orientation
        var globalScaleFactor = 1.5f;
        for (int i = 0; i < points.Count; i++)
        {
            points[i] = new Vector2(points[i].X * globalScaleFactor, -points[i].Y * globalScaleFactor);
        }

        // Triangulate the 2D points
        var triangles = TriangulatePolygon(points);
        if (triangles.Count == 0)
        {
            _logger.LogWarning($"Element {elementId} triangulation failed, skipping");
            return;
        }

        // Extrude the 2D triangles to 3D with Z-offset
        var (vertices, indices) = ExtrudeShape(points, extrusionDepth, zOffset);

        // Add to mesh data with color information
        var startVertexIndex = allVertices.Count;
        var offsetIndices = indices.Select(i => i + startVertexIndex).ToList();

        allVertices.AddRange(vertices);
        allIndices.AddRange(offsetIndices);

        // Store color information for this element
        var triangleCount = indices.Count / 3;
        for (int i = 0; i < triangleCount; i++)
        {
            elementColors.Add(color);
        }

        _logger.LogInformation($"Added {triangleCount} triangles for {elementId} with color {color}");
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

    public (List<Vector3> vertices, List<int> indices) ExtrudeShape(List<Vector2> points, float depth, float zOffset = 0.0f)
    {
        var vertices = new List<Vector3>();
        var indices = new List<int>();

        if (points.Count < 3) return (vertices, indices);

        // Create front face (Z = zOffset)
        var frontVertices = points.Select(p => new Vector3(p.X, p.Y, zOffset)).ToList();
        vertices.AddRange(frontVertices);

        // Create back face (Z = zOffset - depth)
        var backVertices = points.Select(p => new Vector3(p.X, p.Y, zOffset - depth)).ToList();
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

    private string GetElementColor(SvgElement element, string? glassColor = null, string? frameColor = null, bool useStroke = false, Dictionary<string, GradientInfo>? gradientDefinitions = null)
    {
        // Determine color based on whether we want stroke or fill
        if (useStroke)
        {
            // Return stroke color
            if (!string.IsNullOrEmpty(element.Stroke) && element.Stroke != "none" && element.Stroke != "transparent")
            {
                // Handle gradient URLs - parse and extract dominant color
                if (element.Stroke.StartsWith("url(#"))
                {
                    return ParseGradientColor(element.Stroke, gradientDefinitions) ?? "#000000";
                }
                return NormalizeColor(element.Stroke);
            }
        }
        else
        {
            // Return fill color
            if (!string.IsNullOrEmpty(element.Fill) && element.Fill != "none" && element.Fill != "transparent")
            {
                // Handle gradient URLs - parse and extract dominant color
                if (element.Fill.StartsWith("url(#"))
                {
                    return ParseGradientColor(element.Fill, gradientDefinitions) ?? "#00BFFF";
            }
            return NormalizeColor(element.Fill);
            }
        }
        
        // Use provided colors or default colors based on element type and context
        if (element is SvgText)
            return "#000000"; // Black for text
        if (element is SvgLine)
            return "#FF0000"; // Red for dimension lines
        if (element is SvgPolygon)
        {
            // For white polygons, use frame color (they're likely profile elements)
            if (element.Fill == "#FFFFFF" || element.Fill == "white" || element.Fill == "#FFF")
            {
                return frameColor ?? "#65000B"; // Use provided frame color for white profiles
            }
            // For polygons that already have a frame color, keep the original color
            if (element.Fill == "#65000B" || element.Fill == frameColor)
            {
                return element.Fill; // Keep the original frame color
            }
            // For stroke elements, return the stroke color if it exists
            if (useStroke && !string.IsNullOrEmpty(element.Stroke) && element.Stroke != "none")
            {
                return element.Stroke; // Use the actual stroke color
            }
            // For other polygons, use frame color as default
            return frameColor ?? "#65000B";
        }
        if (element is SvgRectangle)
        {
            // For white rectangles, use frame color (they're likely profile elements)
            if (element.Fill == "#FFFFFF" || element.Fill == "white" || element.Fill == "#FFF")
            {
                return frameColor ?? "#65000B"; // Use provided frame color for white profiles
            }
            // For rectangles that already have a frame color, keep the original color
            if (element.Fill == "#65000B" || element.Fill == frameColor)
            {
                return element.Fill; // Keep the original frame color
            }
            // For stroke elements, return the stroke color if it exists
            if (useStroke && !string.IsNullOrEmpty(element.Stroke) && element.Stroke != "none")
            {
                return element.Stroke; // Use the actual stroke color
            }
            // For other rectangles, use glass color
            return glassColor ?? "#00BFFF";
        }
        
        return "default";
    }

    /// <summary>
    /// Parse gradient URL and extract the dominant color
    /// </summary>
    /// <param name="gradientUrl">Gradient URL like "url(#gradientId)"</param>
    /// <param name="gradientDefinitions">Dictionary of gradient definitions</param>
    /// <returns>Dominant color from gradient or null if not found</returns>
    private string? ParseGradientColor(string gradientUrl, Dictionary<string, GradientInfo>? gradientDefinitions)
    {
        if (string.IsNullOrEmpty(gradientUrl) || !gradientUrl.StartsWith("url(#") || gradientDefinitions == null)
            return null;

        // Extract gradient ID from URL
        var gradientId = gradientUrl.Substring(5, gradientUrl.Length - 6); // Remove "url(#" and ")"
        
        if (!gradientDefinitions.TryGetValue(gradientId, out var gradientInfo))
        {
            _logger.LogWarning($"Gradient definition not found for ID: {gradientId}");
            return null;
        }

        // Find the dominant color (highest opacity stop or last stop)
        var dominantStop = gradientInfo.Stops
            .Where(s => s.opacity > 0)
            .OrderByDescending(s => s.opacity)
            .ThenByDescending(s => s.offset)
            .FirstOrDefault();

        if (dominantStop.color != null)
        {
            _logger.LogDebug($"Extracted dominant color {dominantStop.color} from gradient {gradientId}");
            return NormalizeColor(dominantStop.color);
        }

        // Fallback: use the last stop
        var lastStop = gradientInfo.Stops.LastOrDefault();
        if (lastStop.color != null)
        {
            _logger.LogDebug($"Using fallback color {lastStop.color} from gradient {gradientId}");
            return NormalizeColor(lastStop.color);
        }

        return null;
    }

    private bool ShouldSkipElement(SvgElement element, string elementColor, string? glassColor = null, string? frameColor = null)
    {
        // Skip elements with no valid geometry
        if (element is SvgText && string.IsNullOrEmpty(element.Id))
        {
            return true; // Skip anonymous text elements that might cause issues
        }

        // Skip specific colors as requested by user
        if (elementColor == "#FF0000" || elementColor == "#000000" || elementColor == "#0000FF")
        {
            return true; // Skip red, black, and blue meshes
        }

        // Skip elements with gradient URLs that might cause material issues
        // NOTE: This is now handled in GetElementColor by converting gradients to solid colors
        // if (elementColor.Contains("url(#radialGrad"))
        // {
        //     return true;
        // }

        // Allow everything else to generate meshes
        return false;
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