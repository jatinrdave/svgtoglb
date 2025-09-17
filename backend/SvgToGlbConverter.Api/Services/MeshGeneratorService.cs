using System.Numerics;
using System.Xml;
using SvgToGlbConverter.Api.Models;
using NetTopologySuite.Geometries;
using NetTopologySuite.Triangulate;
using SkiaSharp;
using SvgToGlbConverter.Api.Services.Advanced;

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

    public async Task<MeshData> GenerateMeshAsync(List<SvgElement> elements, float extrusionDepth, ConversionOptions options)
    {
        var meshData = new MeshData();
        var allVertices = new List<Vector3>();
        var allIndices = new List<int>();
        var elementColors = new List<string>(); // Track color for each element
        var elementIds = new List<string>(); // Track element ID for each triangle
        var elementLayers = new List<string>(); // Track layer classification for each triangle

        // Enhanced SVG preprocessing - remove unwanted elements and clean structure
        var cleanedElements = PreprocessSvgEnhanced(elements);
        
        _logger.LogInformation($"Processing {cleanedElements.Count} cleaned elements (from {elements.Count} original)");
        
        if (cleanedElements.Count == 0)
        {
            _logger.LogError("No elements remaining after preprocessing! This will result in no geometry.");
            return new MeshData();
        }

        // Group elements by classification for better mesh organization
        var elementGroups = GroupElementsByClassification(cleanedElements);
        _logger.LogInformation($"Element classification result: {elementGroups.Count} groups");
        
        foreach (var group in elementGroups)
        {
            _logger.LogInformation($"Processing {group.Value.Count} elements of type: {group.Key}");
            
            foreach (var element in group.Value)
            {
                try
                {
                    _logger.LogDebug($"Processing {group.Key} element {element.GetType().Name} with ID: {element.Id}");
                    
                    // MINIMAL APPROACH: Create basic geometry for immediate results
                    CreateBasicMesh(element, group.Key, allVertices, allIndices, elementColors, elementIds, elementLayers);
            }
            catch (Exception ex)
            {
                    _logger.LogError(ex, $"Failed to generate mesh for {group.Key} element {element.Id}: {ex.Message}");
                }
            }
        }

        meshData.Vertices = allVertices;
        meshData.Indices = allIndices;
        meshData.ElementColors = elementColors; // Store color information
        meshData.ElementIds = elementIds; // Store element ID information
        meshData.ElementLayers = elementLayers; // Store layer classification information
        
        _logger.LogInformation($"CRITICAL FIX: ElementIds count = {elementIds.Count}, ElementColors count = {elementColors.Count}");
        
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

    private void ProcessElementMesh(List<Vector2> points, string color, string elementId, List<Vector3> allVertices, List<int> allIndices, List<string> elementColors, List<string> elementIds, ConversionOptions options, float extrusionDepth, float zOffset = 0.0f)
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

        // Store color and element ID information for this element
        var triangleCount = indices.Count / 3;
        for (int i = 0; i < triangleCount; i++)
        {
            elementColors.Add(color);
            elementIds.Add(elementId);
        }

        _logger.LogInformation($"Added {triangleCount} triangles for {elementId} with color {color}");
        _logger.LogInformation($"Element ID tracking: Total elementIds count = {elementIds.Count}, Total elementColors count = {elementColors.Count}");
    }

    public List<int> TriangulatePolygon(List<Vector2> points)
    {
        if (points.Count < 3) return new List<int>();

        try
        {
            // Use enhanced triangulation with quality optimization
            return GeometryProcessingUtilities.TriangulationUtilities.ConstrainedDelaunayTriangulation(points);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Enhanced triangulation failed, falling back to ear clipping");
            
            // Fallback to ear clipping
            var triangles = new List<int>();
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
            ElementIds = meshData.ElementIds, // CRITICAL: Preserve element ID information
            ElementLayers = meshData.ElementLayers, // Preserve layer information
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

    private string GetElementColor(SvgElement element, bool useStroke = false, Dictionary<string, GradientInfo>? gradientDefinitions = null)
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
                    return ParseGradientColor(element.Fill, gradientDefinitions) ?? "#808080";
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
            // For stroke elements, return the stroke color if it exists
            if (useStroke && !string.IsNullOrEmpty(element.Stroke) && element.Stroke != "none")
            {
                return element.Stroke; // Use the actual stroke color
            }
            
            // For fill elements, preserve the original fill color
            if (!useStroke && !string.IsNullOrEmpty(element.Fill) && element.Fill != "none" && element.Fill != "transparent")
            {
                // Handle gradient URLs - parse and extract dominant color
                if (element.Fill.StartsWith("url(#"))
                {
                    return ParseGradientColor(element.Fill, gradientDefinitions) ?? "#808080";
                }
                return NormalizeColor(element.Fill);
            }
            
            // Only use frame color as fallback for white elements
            if (element.Fill == "#FFFFFF" || element.Fill == "white" || element.Fill == "#FFF")
            {
                return "#65000B"; // Use default frame color for white profiles
            }
            
            // Default fallback
            return "#65000B";
        }
        if (element is SvgRectangle)
        {
            // For stroke elements, return the stroke color if it exists
            if (useStroke && !string.IsNullOrEmpty(element.Stroke) && element.Stroke != "none")
            {
                return element.Stroke; // Use the actual stroke color
            }
            
            // For fill elements, preserve the original fill color
            if (!useStroke && !string.IsNullOrEmpty(element.Fill) && element.Fill != "none" && element.Fill != "transparent")
            {
                // Handle gradient URLs - parse and extract dominant color
                if (element.Fill.StartsWith("url(#"))
                {
                    return ParseGradientColor(element.Fill, gradientDefinitions) ?? "#808080";
                }
                return NormalizeColor(element.Fill);
            }
            
            // Only use frame color as fallback for white elements
            if (element.Fill == "#FFFFFF" || element.Fill == "white" || element.Fill == "#FFF")
            {
                return "#65000B"; // Use default frame color for white profiles
            }
            
            // Default fallback to glass color
            return "#00BFFF";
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

    private bool ShouldSkipElement(SvgElement element, string elementColor)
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

    #region Enhanced SVG Preprocessing and Element Classification

    /// <summary>
    /// Enhanced SVG preprocessing to remove unwanted elements and clean structure
    /// Based on frontend extractRelevantSVGContent logic
    /// </summary>
    private List<SvgElement> PreprocessSvgEnhanced(List<SvgElement> elements)
    {
        var cleanedElements = new List<SvgElement>();
        
        foreach (var element in elements)
        {
            // Skip unwanted elements based on ID patterns
            if (ShouldSkipElement(element))
            {
                _logger.LogDebug($"Skipping unwanted element: {element.Id}");
                continue;
            }
            
            // Remove empty polygons
            if (IsEmptyPolygon(element))
            {
                _logger.LogDebug($"Skipping empty polygon: {element.Id}");
                continue;
            }
            
            // Process glass gradient elements
            if (IsGlassGradientElement(element))
            {
                _logger.LogDebug($"Processing glass gradient element: {element.Id}");
                // Convert gradient to solid color
                var processedElement = ProcessGlassGradientElement(element);
                if (processedElement != null)
                {
                    cleanedElements.Add(processedElement);
                }
                continue;
            }
            
            cleanedElements.Add(element);
        }
        
        _logger.LogInformation($"SVG preprocessing: {elements.Count} -> {cleanedElements.Count} elements");
        return cleanedElements;
    }

    /// <summary>
    /// Determines if an element should be skipped based on ID patterns
    /// MIRRORS FRONTEND: Matches .extractRelevantSVGContent() skip patterns exactly
    /// </summary>
    private bool ShouldSkipElement(SvgElement element)
    {
        if (string.IsNullOrEmpty(element.Id))
            return false;
            
        var id = element.Id.ToLower();
        
        // Skip patterns matching frontend logic exactly
        var skipPatterns = new[]
        {
            "hordims", "verdims", "viewfromtext", "saleslineitem",
            "straighline", "leftarrowline", "rightarrowline",
            "viewfromoutside-int-h-", "viewfromoutside-int-v-",
            "viewfrominside-int-h-", "viewfrominside-int-v-",
            "text" // Skip text elements as they're not needed for 3D geometry
        };
        
        return skipPatterns.Any(pattern => id.Contains(pattern));
    }

    /// <summary>
    /// Checks if a polygon element is empty (no valid points)
    /// </summary>
    private bool IsEmptyPolygon(SvgElement element)
    {
        if (element is SvgPolygon polygon)
        {
            var pointsString = polygon.GetAttribute("points");
            return string.IsNullOrEmpty(pointsString) || pointsString.Trim() == "";
        }
        return false;
    }

    /// <summary>
    /// Checks if an element is a glass gradient element
    /// MIRRORS FRONTEND: Matches gradient replacement logic exactly
    /// </summary>
    private bool IsGlassGradientElement(SvgElement element)
    {
        if (string.IsNullOrEmpty(element.Id))
            return false;
            
        // Check for glass gradient patterns (matches frontend logic)
        return element.Id.Contains("Glass-Gradient") || 
               (element.Fill != null && element.Fill.StartsWith("url(#radialGrad"));
    }

    /// <summary>
    /// Processes glass gradient elements by converting them to solid colors
    /// </summary>
    private SvgElement? ProcessGlassGradientElement(SvgElement element)
    {
        // Convert gradient to solid glass color
        if (element is SvgPolygon polygon)
        {
            polygon.Fill = "#4CC9F0"; // Light blue glass color
            polygon.FillOpacity = 0.3f; // Semi-transparent
            return polygon;
        }
        else if (element is SvgRectangle rectangle)
        {
            rectangle.Fill = "#4CC9F0";
            rectangle.FillOpacity = 0.3f;
            return rectangle;
        }
        
        return element;
    }

    /// <summary>
    /// Enhanced element classification system matching frontend logic
    /// </summary>
    private string ClassifyElement(SvgElement element)
    {
        // First, try WMPC data classification
        var wmpcClassification = ClassifyByWmpcData(element);
        if (!string.IsNullOrEmpty(wmpcClassification))
        {
            _logger.LogInformation($"Element {element.Id} classified as {wmpcClassification} by WMPC data");
            return wmpcClassification;
        }
        
        // Then, try ID pattern classification
        var idClassification = ClassifyByIdPattern(element);
        if (!string.IsNullOrEmpty(idClassification))
        {
            _logger.LogInformation($"Element {element.Id} classified as {idClassification} by ID pattern");
            return idClassification;
        }
        
        // Finally, try color-based classification
        var colorClassification = ClassifyByColor(element);
        if (!string.IsNullOrEmpty(colorClassification))
        {
            _logger.LogInformation($"Element {element.Id} classified as {colorClassification} by color");
            return colorClassification;
        }
        
        _logger.LogInformation($"Element {element.Id} classified as Default (no specific classification found)");
        return "Default";
    }

    /// <summary>
    /// Classifies elements based on WMPC data (most accurate)
    /// </summary>
    private string ClassifyByWmpcData(SvgElement element)
    {
        try
        {
            if (!string.IsNullOrEmpty(element.Id))
            {
                var doc = new XmlDocument();
                var xmlString = $"<element id=\"{element.Id}\" wmpc=\"{element.GetAttribute("wmpc")}\" />";
                doc.LoadXml(xmlString);
                var xmlElement = doc.DocumentElement;
                
                if (xmlElement != null)
                {
                    var wmpcData = ParseWmpcData(xmlElement);
                    if (wmpcData?.PositionCode?.Length > 0)
                    {
                        var positionCodeFirstChar = wmpcData.PositionCode[0];
                        return positionCodeFirstChar switch
                        {
                            'S' => "Sash",
                            'F' => "Frame",
                            'G' => "Glass",
                            'M' => "Mullion",
                            'T' => "Transom",
                            _ => ""
                        };
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogDebug($"Error parsing WMPC data for element {element.Id}: {ex.Message}");
        }
        
        return "";
    }

    /// <summary>
    /// Classifies elements based on ID patterns
    /// </summary>
    private string ClassifyByIdPattern(SvgElement element)
    {
        if (string.IsNullOrEmpty(element.Id))
            return "";
            
        var id = element.Id.ToLower();
        
        if (id.Contains("glass")) return "Glass";
        if (id.Contains("sash")) return "Sash";
        if (id.Contains("profile")) return "Frame";
        if (id.Contains("mullion")) return "Mullion";
        if (id.Contains("transom")) return "Transom";
        if (id.Contains("polygon")) return "Polygon";
        
        return "";
    }

    /// <summary>
    /// Classifies elements based on color properties and opacity
    /// This is CRITICAL for proper glass identification
    /// </summary>
    private string ClassifyByColor(SvgElement element)
    {
        // Check for glass elements with specific colors and opacity
        if (element.Fill == "#00BFFF" || element.Fill == "#0FF" || element.Fill == "#4CC9F0")
        {
            // Check if it's transparent (glass) or opaque (frame)
            if (element.FillOpacity == 0.0f || element.FillOpacity == 0)
            {
                return "Glass"; // Transparent blue = glass
            }
            else
            {
                return "Frame"; // Opaque blue = frame
            }
        }
        
        // Frame colors (always opaque)
        if (element.Fill == "#65000B" || element.Fill == "#FFF" || element.Fill == "#FFFFFF")
        {
            return "Frame";
        }
        
        // Gradient glass (always glass)
        if (element.Fill != null && element.Fill.StartsWith("url(#radialGrad"))
        {
            return "Glass";
        }
        
        // Check for transparent elements (likely glass)
        if (element.FillOpacity == 0.0f || element.FillOpacity == 0)
        {
            return "Glass";
        }
        
        return "";
    }

    /// <summary>
    /// Groups elements by their classification for better mesh organization
    /// </summary>
    private Dictionary<string, List<SvgElement>> GroupElementsByClassification(List<SvgElement> elements)
    {
        var groups = new Dictionary<string, List<SvgElement>>();
        
        foreach (var element in elements)
        {
            var classification = ClassifyElement(element);
            
            if (!groups.ContainsKey(classification))
            {
                groups[classification] = new List<SvgElement>();
            }
            
            groups[classification].Add(element);
        }
        
        return groups;
    }

    /// <summary>
    /// MINIMAL: Create basic mesh for immediate results
    /// </summary>
    private void CreateBasicMesh(SvgElement element, string classification, 
        List<Vector3> allVertices, List<int> allIndices, List<string> elementColors, List<string> elementIds, List<string> elementLayers)
    {
        _logger.LogInformation($"MINIMAL: Creating basic mesh for element {element.Id} of type {element.GetType().Name}");
        
        // Get basic properties
        var layerDepth = LAYER_DEPTHS.ContainsKey(classification) ? LAYER_DEPTHS[classification] : LAYER_DEPTHS["Default"];
        var centerZ = GetLayerCenterZ(classification, LAYER_DEPTHS);
        var color = GetElementColorForClassification(element, classification);
        
        // Create proper SVG geometry based on element type
        List<Vector2> points;
        
        if (element is SvgPolygon polygon)
        {
            // Use actual polygon points
            points = polygon.Points.Select(p => new Vector2(p.X, p.Y)).ToList();
            _logger.LogInformation($"PROPER GEOMETRY: Using {points.Count} actual polygon points for {element.Id}");
        }
        else if (element is SvgRectangle rect)
        {
            // Create proper rectangle from SVG rectangle
            points = new List<Vector2>
            {
                new Vector2(rect.X, rect.Y),
                new Vector2(rect.X + rect.Width, rect.Y),
                new Vector2(rect.X + rect.Width, rect.Y + rect.Height),
                new Vector2(rect.X, rect.Y + rect.Height)
            };
            _logger.LogInformation($"PROPER GEOMETRY: Using actual rectangle dimensions for {element.Id}");
        }
        else if (element is SvgPath path)
        {
            // Extract points from path (simplified)
            points = ExtractPathPoints(path);
            _logger.LogInformation($"PROPER GEOMETRY: Extracted {points.Count} points from path {element.Id}");
        }
        else
        {
            // Fallback to simple rectangle
            points = new List<Vector2>
            {
                new Vector2(0, 0),
                new Vector2(10, 0),
                new Vector2(10, 10),
                new Vector2(0, 10)
            };
            _logger.LogInformation($"PROPER GEOMETRY: Using fallback rectangle for {element.Id}");
        }
        
        // Use different depths based on element type for realistic layering
        var thinDepth = GetElementDepth(element, classification);
        
        // Create proper extruded mesh with actual geometry
        CreateExtrudedMeshSimple(points, thinDepth, centerZ, color, element.Id, allVertices, allIndices, elementColors, elementIds, elementLayers, classification);
        
        _logger.LogInformation($"CRITICAL: Added element {element.Id} to tracking lists");
        
        _logger.LogInformation($"MINIMAL: Created basic mesh for element {element.Id} - vertices: {allVertices.Count}, indices: {allIndices.Count}");
    }

    /// <summary>
    /// SIMPLIFIED: Direct mesh generation for immediate results
    /// </summary>
    private void ProcessElementSimplified(SvgElement element, string classification, 
        List<Vector3> allVertices, List<int> allIndices, List<string> elementColors, List<string> elementIds, List<string> elementLayers,
        ConversionOptions options)
    {
        // Get the appropriate layer depth for this classification
        var layerDepth = LAYER_DEPTHS.ContainsKey(classification) ? LAYER_DEPTHS[classification] : LAYER_DEPTHS["Default"];
        
        // Calculate the center Z position for this layer
        var centerZ = GetLayerCenterZ(classification, LAYER_DEPTHS);
        
        // Get the appropriate color for this element type
        var elementColor = GetElementColorForClassification(element, classification);
        
        _logger.LogInformation($"SIMPLIFIED: Processing element {element.Id} with classification {classification}, depth {layerDepth.Depth}, centerZ {centerZ}, color {elementColor}");
        _logger.LogInformation($"SIMPLIFIED: Element type: {element.GetType().Name}, Fill: '{element.Fill}', FillOpacity: {element.FillOpacity}");
        
        // Direct mesh generation based on element type
        switch (element)
        {
            case SvgRectangle rectangle:
                ProcessRectangleDirect(rectangle, layerDepth, centerZ, elementColor, element.Id, allVertices, allIndices, elementColors, elementIds, elementLayers, classification);
                break;
            case SvgPolygon polygon:
                ProcessPolygonDirect(polygon, layerDepth, centerZ, elementColor, element.Id, allVertices, allIndices, elementColors, elementIds, elementLayers, classification);
                break;
            case SvgPath path:
                ProcessPathDirect(path, layerDepth, centerZ, elementColor, element.Id, allVertices, allIndices, elementColors, elementIds, elementLayers, classification);
                break;
            default:
                _logger.LogWarning($"SIMPLIFIED: Unsupported element type {element.GetType().Name} for element {element.Id}");
                break;
        }
    }

    /// <summary>
    /// SIMPLIFIED: Direct rectangle processing
    /// </summary>
    private void ProcessRectangleDirect(SvgRectangle rectangle, LayerDepth layerDepth, float centerZ, string color, string elementId,
        List<Vector3> allVertices, List<int> allIndices, List<string> elementColors, List<string> elementIds, List<string> elementLayers, string classification)
    {
        _logger.LogInformation($"SIMPLIFIED: Processing rectangle {elementId} at ({rectangle.X}, {rectangle.Y}) size {rectangle.Width}x{rectangle.Height}");
        
        // Create rectangle points
        var points = new List<Vector2>
        {
            new Vector2(rectangle.X, rectangle.Y),
            new Vector2(rectangle.X + rectangle.Width, rectangle.Y),
            new Vector2(rectangle.X + rectangle.Width, rectangle.Y + rectangle.Height),
            new Vector2(rectangle.X, rectangle.Y + rectangle.Height)
        };
        
        // Use simple extrusion
        CreateExtrudedMeshSimple(points, layerDepth.Depth, centerZ, color, elementId, allVertices, allIndices, elementColors, elementIds, elementLayers, classification);
    }

    /// <summary>
    /// SIMPLIFIED: Direct polygon processing
    /// </summary>
    private void ProcessPolygonDirect(SvgPolygon polygon, LayerDepth layerDepth, float centerZ, string color, string elementId,
        List<Vector3> allVertices, List<int> allIndices, List<string> elementColors, List<string> elementIds, List<string> elementLayers, string classification)
    {
        _logger.LogInformation($"SIMPLIFIED: Processing polygon {elementId} with {polygon.Points.Count} points");
        
        // Use simple extrusion
        CreateExtrudedMeshSimple(polygon.Points, layerDepth.Depth, centerZ, color, elementId, allVertices, allIndices, elementColors, elementIds, elementLayers, classification);
    }

    /// <summary>
    /// SIMPLIFIED: Direct path processing
    /// </summary>
    private void ProcessPathDirect(SvgPath path, LayerDepth layerDepth, float centerZ, string color, string elementId,
        List<Vector3> allVertices, List<int> allIndices, List<string> elementColors, List<string> elementIds, List<string> elementLayers, string classification)
    {
        _logger.LogInformation($"SIMPLIFIED: Processing path {elementId}");
        
        // Convert path to points
        var points = path.ToPoints(50);
        
        if (points.Count >= 3)
        {
            // Use simple extrusion
            CreateExtrudedMeshSimple(points, layerDepth.Depth, centerZ, color, elementId, allVertices, allIndices, elementColors, elementIds, elementLayers, classification);
        }
        else
        {
            _logger.LogWarning($"SIMPLIFIED: Path {elementId} has insufficient points ({points.Count})");
        }
    }

    /// <summary>
    /// Enhanced element processing with proper classification and layer depth
    /// </summary>
    private void ProcessElementWithEnhancedClassification(SvgElement element, string classification, 
        List<Vector3> allVertices, List<int> allIndices, List<string> elementColors, List<string> elementIds, List<string> elementLayers,
        ConversionOptions options)
    {
        // Get the appropriate layer depth for this classification
        var layerDepth = LAYER_DEPTHS.ContainsKey(classification) ? LAYER_DEPTHS[classification] : LAYER_DEPTHS["Default"];
        
        // Calculate the center Z position for this layer
        var centerZ = GetLayerCenterZ(classification, LAYER_DEPTHS);
        
        // Get the appropriate color for this element type
        var elementColor = GetElementColorForClassification(element, classification);
        
        _logger.LogInformation($"Processing element {element.Id} with classification {classification}, depth {layerDepth.Depth}, centerZ {centerZ}, color {elementColor}");
        
        // Use sophisticated SVGLoader.createShapes() equivalent for all elements
        ProcessElementWithAdvancedGeometry(element, layerDepth, centerZ, elementColor, element.Id, allVertices, allIndices, elementColors, elementIds, elementLayers, classification, options);
    }

    /// <summary>
    /// Processes element with advanced geometry using SVGLoader.createShapes() equivalent
    /// This provides the sophisticated geometry detail that matches the frontend
    /// </summary>
    private void ProcessElementWithAdvancedGeometry(SvgElement element, LayerDepth layerDepth, float centerZ, 
        string elementColor, string elementId, List<Vector3> allVertices, List<int> allIndices, 
        List<string> elementColors, List<string> elementIds, List<string> elementLayers, string classification, ConversionOptions options)
    {
        _logger.LogInformation($"ProcessElementWithAdvancedGeometry called for element {elementId} of type {element.GetType().Name}");
        
        // Determine if element has fill and stroke
        var hasFill = !string.IsNullOrEmpty(element.Fill) && 
                     element.Fill != "none" && 
                     element.FillOpacity > 0;
        var hasStroke = !string.IsNullOrEmpty(element.Stroke) && 
                       element.Stroke != "none" && 
                       element.StrokeOpacity > 0;
        
        _logger.LogInformation($"Element {elementId} fill analysis: Fill='{element.Fill}', FillOpacity={element.FillOpacity}, hasFill={hasFill}");
        _logger.LogInformation($"Element {elementId} stroke analysis: Stroke='{element.Stroke}', StrokeOpacity={element.StrokeOpacity}, hasStroke={hasStroke}");

        // Process fill mesh using ExtrudeGeometry equivalent
        if (hasFill)
        {
            _logger.LogInformation($"Processing FILL for element {element.Id} with color {elementColor} (depth: {layerDepth.Depth}, centerZ: {centerZ})");
            
            if (!ShouldSkipElement(element, elementColor))
            {
                // Use enhanced shape processing like SVGLoader.createShapes()
                var shapes = CreateShapesFromElement(element);
                _logger.LogInformation($"CreateShapesFromElement returned {shapes.Count} shapes for element {elementId}");
                
                foreach (var shape in shapes)
                {
                    // Determine tessellation based on whether the shape contains curves (like frontend)
                    var hasCurves = HasCurvesInShape(shape);
                    var tessellation = hasCurves ? 400 : 100; // Higher tessellation for smoother geometry
                    
                    _logger.LogInformation($"Processing shape with {shape.Points.Count} points, hasCurves: {hasCurves}, tessellation: {tessellation}");
                    
                    // Get points with adaptive tessellation
                    var points = GetShapePoints(shape, tessellation);
                    _logger.LogInformation($"GetShapePoints returned {points.Count} points for element {elementId}");
                    
                    if (points.Count >= 3)
                    {
                        // Use CreateExtrudedMesh (ExtrudeGeometry equivalent)
                        CreateExtrudedMesh(points, layerDepth.Depth, centerZ, elementColor, elementId, allVertices, allIndices, elementColors, elementIds, elementLayers, classification);
                    }
                    else
                    {
                        _logger.LogWarning($"Insufficient points ({points.Count}) for element {elementId}, skipping mesh creation");
                    }
                }
            }
        }

        // Process stroke mesh with minimal depth
        if (hasStroke)
        {
            var strokeColor = GetElementColor(element, useStroke: true, _svgParser.GetGradientDefinitions());
            _logger.LogInformation($"Processing STROKE for element {element.Id} with color {strokeColor}");
            
            if (!ShouldSkipElement(element, strokeColor))
            {
                var strokePoints = element.ToStrokePoints(options.GenerateUVCoordinates ? 100 : 100);
                var strokeExtrusionDepth = Math.Min(layerDepth.Depth * 0.1f, 0.5f);
                // Use CreateExtrudedMesh for stroke processing too
                CreateExtrudedMesh(strokePoints, strokeExtrusionDepth, centerZ + 0.01f, strokeColor, elementId + "_Stroke", allVertices, allIndices, elementColors, elementIds, elementLayers, classification);
            }
        }
    }

    /// <summary>
    /// Gets the appropriate color for an element based on its classification
    /// MIRRORS FRONTEND: Match frontend logic exactly - use element fill color directly
    /// </summary>
    private string GetElementColorForClassification(SvgElement element, string classification)
    {
        // For Glass elements with fill-opacity="0" or specific glass colors, use transparent blue
        if (classification == "Glass" && (element.FillOpacity == 0.0f || element.Fill == "#00BFFF" || element.Fill == "#4CC9F0"))
        {
            return "#00BFFF"; // Use the original blue color for transparent glass
        }
        
        // Match frontend logic: use element.Fill directly like path.userData.style.fill
        if (!string.IsNullOrEmpty(element.Fill) && element.Fill != "none" && element.Fill != "transparent")
        {
            // Handle gradient URLs - convert to solid color
            if (element.Fill.StartsWith("url(#"))
            {
                return "#00aaff"; // Match frontend fallback color
            }
            return NormalizeColor(element.Fill);
        }
        
        // Use frontend fallback color
        return "#00aaff";
    }

    /// <summary>
    /// Gets the appropriate glass color with proper transparency
    /// Match frontend logic exactly
    /// </summary>
    private string GetGlassColor(SvgElement element)
    {
        // Match frontend logic: use element.Fill directly like path.userData.style.fill
        if (!string.IsNullOrEmpty(element.Fill) && element.Fill != "none" && element.Fill != "transparent")
        {
            // Handle gradient URLs - convert to solid color
            if (element.Fill.StartsWith("url(#"))
            {
                return "#00aaff"; // Match frontend fallback color
            }
            return NormalizeColor(element.Fill);
        }
        
        // Use frontend fallback color
        return "#00aaff";
    }

    /// <summary>
    /// Processes a polygon with proper classification and layer depth
    /// Uses improved extrusion algorithm similar to Three.js ExtrudeGeometry
    /// </summary>
    private void ProcessPolygonWithClassification(SvgPolygon polygon, LayerDepth layerDepth, float centerZ, 
        string color, string elementId, List<Vector3> allVertices, List<int> allIndices, List<string> elementColors, List<string> elementIds, List<string> elementLayers, string classification)
    {
        var pointsString = polygon.GetAttribute("points");
        if (string.IsNullOrEmpty(pointsString))
            return;

        var points = ParsePolygonPoints(pointsString);
        if (points.Count < 3)
            return;

        // Use improved extrusion algorithm similar to Three.js ExtrudeGeometry
        CreateExtrudedMesh(points, layerDepth.Depth, centerZ, color, elementId, allVertices, allIndices, elementColors, elementIds, elementLayers, classification);
    }

    /// <summary>
    /// Processes a rectangle with proper classification and layer depth
    /// Uses improved extrusion algorithm similar to Three.js ExtrudeGeometry
    /// </summary>
    private void ProcessRectangleWithClassification(SvgRectangle rectangle, LayerDepth layerDepth, float centerZ, 
        string color, string elementId, List<Vector3> allVertices, List<int> allIndices, List<string> elementColors, List<string> elementIds, List<string> elementLayers, string classification)
    {
        // Convert rectangle to points and use the improved extrusion method
        var points = new List<Vector2>
        {
            new Vector2(rectangle.X, rectangle.Y),
            new Vector2(rectangle.X + rectangle.Width, rectangle.Y),
            new Vector2(rectangle.X + rectangle.Width, rectangle.Y + rectangle.Height),
            new Vector2(rectangle.X, rectangle.Y + rectangle.Height)
        };
        
        // Use improved extrusion algorithm similar to Three.js ExtrudeGeometry
        CreateExtrudedMesh(points, layerDepth.Depth, centerZ, color, elementId, allVertices, allIndices, elementColors, elementIds, elementLayers, classification);
    }

    /// <summary>
    /// Processes a line element
    /// </summary>
    private void ProcessLineWithClassification(SvgLine line, string color, string elementId,
        List<Vector3> allVertices, List<int> allIndices, List<string> elementColors, List<string> elementIds, List<string> elementLayers, string classification)
    {
        // For lines, create a simple line segment
        var startIndex = allVertices.Count;
        
        allVertices.Add(new Vector3(line.X1, line.Y1, 0));
        allVertices.Add(new Vector3(line.X2, line.Y2, 0));
        
        // Lines don't create triangles, but we add them to the color and element ID lists
        elementColors.Add(color);
        elementColors.Add(color);
        elementIds.Add(elementId);
        elementIds.Add(elementId);
        elementLayers.Add(classification);
        elementLayers.Add(classification);
    }

    /// <summary>
    /// Parses polygon points from a string
    /// </summary>
    private List<Vector2> ParsePolygonPoints(string points)
    {
        var result = new List<Vector2>();
        
        if (string.IsNullOrEmpty(points))
            return result;
        
        var coords = points.Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries);
        
        for (int i = 0; i < coords.Length - 1; i += 2)
        {
            if (float.TryParse(coords[i], out float x) && float.TryParse(coords[i + 1], out float y))
            {
                result.Add(new Vector2(x, y));
            }
        }
        
        return result;
    }

    #endregion

    #region SVGLoader.createShapes() Equivalent Methods

    /// <summary>
    /// Creates shapes from SVG element (equivalent to SVGLoader.createShapes())
    /// </summary>
    private List<ShapeData> CreateShapesFromElement(SvgElement element)
    {
        var shapes = new List<ShapeData>();
        
        switch (element)
        {
            case SvgPolygon polygon:
                shapes.Add(new ShapeData
                {
                    Points = polygon.Points,
                    HasCurves = false,
                    ElementType = "Polygon"
                });
                break;
                
            case SvgRectangle rectangle:
                shapes.Add(new ShapeData
                {
                    Points = new List<Vector2>
                    {
                        new Vector2(rectangle.X, rectangle.Y),
                        new Vector2(rectangle.X + rectangle.Width, rectangle.Y),
                        new Vector2(rectangle.X + rectangle.Width, rectangle.Y + rectangle.Height),
                        new Vector2(rectangle.X, rectangle.Y + rectangle.Height)
                    },
                    HasCurves = false,
                    ElementType = "Rectangle"
                });
                break;
                
            case SvgPath path:
                shapes.AddRange(ParsePathToShapes(path.PathData));
                break;
                
            case SvgText text:
                // For text, create a simple rectangle shape
                shapes.Add(new ShapeData
                {
                    Points = new List<Vector2>
                    {
                        new Vector2(text.X, text.Y),
                        new Vector2(text.X + 100, text.Y), // Default width
                        new Vector2(text.X + 100, text.Y + 20), // Default height
                        new Vector2(text.X, text.Y + 20)
                    },
                    HasCurves = false,
                    ElementType = "Text"
                });
                break;
        }
        
        return shapes;
    }

    /// <summary>
    /// Parses SVG path data into shapes using SkiaSharp (similar to SVGLoader.createShapes())
    /// ADVANCED: Uses SkiaSharp for sophisticated SVG path parsing
    /// </summary>
    private List<ShapeData> ParsePathToShapes(string pathData)
    {
        var shapes = new List<ShapeData>();
        
        if (string.IsNullOrEmpty(pathData))
            return shapes;
            
        try
        {
            // Use SkiaSharp to parse SVG path (similar to Three.js SVGLoader)
            using var path = SKPath.ParseSvgPathData(pathData);
            if (path == null) return shapes;
            
            // Convert SkiaSharp path to our shape data
            var points = new List<Vector2>();
            var hasCurves = false;
            
            // Extract points from the path
            using var iterator = path.CreateIterator(false);
            var pointsArray = new SKPoint[4];
            var verb = SKPathVerb.Move;
            
            while ((verb = iterator.Next(pointsArray)) != SKPathVerb.Done)
            {
                switch (verb)
                {
                    case SKPathVerb.Move:
                        points.Add(new Vector2(pointsArray[0].X, pointsArray[0].Y));
                        break;
                    case SKPathVerb.Line:
                        points.Add(new Vector2(pointsArray[1].X, pointsArray[1].Y));
                        break;
                    case SKPathVerb.Quad:
                    case SKPathVerb.Conic:
                    case SKPathVerb.Cubic:
                        hasCurves = true;
                        // For curves, add multiple interpolated points
                        var curvePoints = InterpolateCurve(pointsArray, verb);
                        points.AddRange(curvePoints);
                        break;
                    case SKPathVerb.Close:
                        // Path closed, shape complete
                        break;
                }
            }
            
            if (points.Count >= 3)
            {
                shapes.Add(new ShapeData
                {
                    Points = points,
                    HasCurves = hasCurves,
                    ElementType = "Path"
                });
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning($"Failed to parse SVG path with SkiaSharp: {ex.Message}");
            // Fallback to simple parsing
            return ParsePathToShapesSimple(pathData);
        }
        
        return shapes;
    }
    
    /// <summary>
    /// Fallback simple path parsing
    /// </summary>
    private List<ShapeData> ParsePathToShapesSimple(string pathData)
    {
        var shapes = new List<ShapeData>();
        var points = new List<Vector2>();
        var hasCurves = pathData.Contains("C") || pathData.Contains("S") || pathData.Contains("Q") || pathData.Contains("A");
        
        // Basic coordinate extraction
        var coords = System.Text.RegularExpressions.Regex.Matches(pathData, @"-?\d+\.?\d*");
        for (int i = 0; i < coords.Count - 1; i += 2)
        {
            if (float.TryParse(coords[i].Value, out float x) && float.TryParse(coords[i + 1].Value, out float y))
            {
                points.Add(new Vector2(x, y));
            }
        }
        
        if (points.Count >= 3)
        {
            shapes.Add(new ShapeData
            {
                Points = points,
                HasCurves = hasCurves,
                ElementType = "Path"
            });
        }
        
        return shapes;
    }
    
    /// <summary>
    /// Interpolates curve points for smooth geometry with adaptive resolution
    /// </summary>
    private List<Vector2> InterpolateCurve(SKPoint[] points, SKPathVerb verb)
    {
        var result = new List<Vector2>();
        var baseTessellation = 100; // Base tessellation
        
        switch (verb)
        {
            case SKPathVerb.Quad:
                // Quadratic Bézier curve with adaptive resolution
                var quadResolution = baseTessellation;
                try
                {
                    var p0 = new Vector2(points[0].X, points[0].Y);
                    var p1 = new Vector2(points[1].X, points[1].Y);
                    var p2 = new Vector2(points[2].X, points[2].Y);
                    // Use dummy control point for quadratic curve
                    quadResolution = GeometryProcessingUtilities.CurveAnalyzer.CalculateOptimalResolution(p0, p1, p2, p2, 20, 200);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to calculate adaptive resolution for quadratic curve, using base resolution");
                }
                
                for (int i = 0; i <= quadResolution; i++)
                {
                    var t = (float)i / quadResolution;
                    var point = QuadraticBezier(points[0], points[1], points[2], t);
                    result.Add(new Vector2(point.X, point.Y));
                }
                break;
            case SKPathVerb.Cubic:
                // Cubic Bézier curve with adaptive resolution
                var cubicResolution = baseTessellation;
                try
                {
                    var p0 = new Vector2(points[0].X, points[0].Y);
                    var p1 = new Vector2(points[1].X, points[1].Y);
                    var p2 = new Vector2(points[2].X, points[2].Y);
                    var p3 = new Vector2(points[3].X, points[3].Y);
                    cubicResolution = GeometryProcessingUtilities.CurveAnalyzer.CalculateOptimalResolution(p0, p1, p2, p3, 20, 200);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to calculate adaptive resolution for cubic curve, using base resolution");
                }
                
                for (int i = 0; i <= cubicResolution; i++)
                {
                    var t = (float)i / cubicResolution;
                    var point = CubicBezier(points[0], points[1], points[2], points[3], t);
                    result.Add(new Vector2(point.X, point.Y));
                }
                break;
        }
        
        return result;
    }
    
    /// <summary>
    /// Quadratic Bézier curve calculation
    /// </summary>
    private SKPoint QuadraticBezier(SKPoint p0, SKPoint p1, SKPoint p2, float t)
    {
        var x = (1 - t) * (1 - t) * p0.X + 2 * (1 - t) * t * p1.X + t * t * p2.X;
        var y = (1 - t) * (1 - t) * p0.Y + 2 * (1 - t) * t * p1.Y + t * t * p2.Y;
        return new SKPoint(x, y);
    }
    
    /// <summary>
    /// Cubic Bézier curve calculation
    /// </summary>
    private SKPoint CubicBezier(SKPoint p0, SKPoint p1, SKPoint p2, SKPoint p3, float t)
    {
        var x = (1 - t) * (1 - t) * (1 - t) * p0.X + 3 * (1 - t) * (1 - t) * t * p1.X + 
                3 * (1 - t) * t * t * p2.X + t * t * t * p3.X;
        var y = (1 - t) * (1 - t) * (1 - t) * p0.Y + 3 * (1 - t) * (1 - t) * t * p1.Y + 
                3 * (1 - t) * t * t * p2.Y + t * t * t * p3.Y;
        return new SKPoint(x, y);
    }

    /// <summary>
    /// Determines if a shape contains curves (equivalent to frontend curve detection)
    /// </summary>
    private bool HasCurvesInShape(ShapeData shape)
    {
        return shape.HasCurves;
    }

    /// <summary>
    /// Gets shape points with specified tessellation (equivalent to shape.getPoints(tessellation))
    /// </summary>
    private List<Vector2> GetShapePoints(ShapeData shape, int tessellation)
    {
        if (shape.HasCurves && tessellation > 10)
        {
            // For curves, interpolate more points
            return InterpolateCurvePoints(shape.Points, tessellation);
        }
        else
        {
            // For straight lines, use original points
            return shape.Points;
        }
    }

    /// <summary>
    /// Interpolates points along curves for smoother geometry
    /// Enhanced to create much more detailed geometry like Three.js shape.getPoints()
    /// </summary>
    private List<Vector2> InterpolateCurvePoints(List<Vector2> originalPoints, int tessellation)
    {
        if (originalPoints.Count < 2)
            return originalPoints;
            
        var interpolatedPoints = new List<Vector2>();
        
        // Use higher tessellation for much smoother curves
        var actualTessellation = Math.Max(tessellation, 50);
        
        for (int i = 0; i < originalPoints.Count - 1; i++)
        {
            var start = originalPoints[i];
            var end = originalPoints[i + 1];
            
            // Add start point
            interpolatedPoints.Add(start);
            
            // Interpolate between start and end with higher resolution
            for (int j = 1; j < actualTessellation; j++)
            {
                var t = (float)j / actualTessellation;
                
                // Use smooth interpolation for better curve quality
                var smoothT = t * t * (3.0f - 2.0f * t); // Smoothstep function
                
                var interpolated = new Vector2(
                    start.X + (end.X - start.X) * smoothT,
                    start.Y + (end.Y - start.Y) * smoothT
                );
                interpolatedPoints.Add(interpolated);
            }
        }
        
        // Add the last point
        interpolatedPoints.Add(originalPoints[originalPoints.Count - 1]);
        
        return interpolatedPoints;
    }

    /// <summary>
    /// Shape data structure for processing
    /// </summary>
    private class ShapeData
    {
        public List<Vector2> Points { get; set; } = new List<Vector2>();
        public bool HasCurves { get; set; }
        public string ElementType { get; set; } = "";
    }

    #endregion

    #region Layer Depth System (Inspired by Angular Three.js Component)

    // Layer depth configuration matching frontend logic exactly
    private readonly Dictionary<string, LayerDepth> LAYER_DEPTHS = new()
    {
        { "Frame", new LayerDepth { Depth = 50 } },    // Frame: 50 (matching frontend)
        { "Sash", new LayerDepth { Depth = 50 } },     // Sash: 50 (matching frontend)
        { "Glass", new LayerDepth { Depth = 10 } },    // Glass: 10 (matching frontend)
        { "Mullion", new LayerDepth { Depth = 30 } },  // Mullion: 30 (matching frontend)
        { "Transom", new LayerDepth { Depth = 30 } },  // Transom: 30 (matching frontend)
        { "Polygon", new LayerDepth { Depth = 12 } },  // Polygon: 12 (matching frontend)
        { "Default", new LayerDepth { Depth = 0 } }    // Default: 0 (matching frontend)
    };

    // Constants for dynamic depth adjustment
    private readonly Dictionary<string, float> LAYER_CONSTANTS = new()
    {
        { "SashOffset", 2f },
        { "MullionOffset", 0.8f },
        { "TransomOffset", 0.5f }
    };

    // WMPC data structure for element classification
    private class WmpcData
    {
        public string FrameNo { get; set; } = "0";
        public string SashID { get; set; } = "0";
        public string GlassSequenceID { get; set; } = "0";
        public string PieceID { get; set; } = "0";
        public string PositionCode { get; set; } = "";
    }

    private class LayerDepth
    {
        public float Depth { get; set; }
    }

    /// <summary>
    /// Determines if Sash or Transom/Mullion is drawn first based on position code
    /// </summary>
    private bool IsSashOnFrame(string svgContent)
    {
        try
        {
            var doc = new XmlDocument();
            doc.LoadXml(svgContent);
            
            var elements = doc.SelectNodes("//*[@id]");
            if (elements == null) return true;

            foreach (XmlElement element in elements)
            {
                var wmpcData = ParseWmpcData(element);
                if (wmpcData?.PositionCode?.Length > 0)
                {
                    var positionCodeFirstChar = wmpcData.PositionCode[0].ToString();
                    if (positionCodeFirstChar == "S")
                        return false; // Sash is drawn first
                    else if (positionCodeFirstChar == "F")
                        return true; // Transom/Mullion is drawn first
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning($"Error parsing SVG for sash detection: {ex.Message}");
        }
        
        return true; // Default to Transom/Mullion first
    }

    /// <summary>
    /// Adjusts Transom and Mullion depths based on drawing order
    /// </summary>
    private void AdjustTMDepth(bool isSashOnFrame, Dictionary<string, LayerDepth> layerDepths)
    {
        if (isSashOnFrame)
        {
            layerDepths["Sash"].Depth = LAYER_DEPTHS["Frame"].Depth + LAYER_CONSTANTS["SashOffset"];
        }
        else
        {
            layerDepths["Sash"].Depth = LAYER_DEPTHS["Frame"].Depth - LAYER_CONSTANTS["SashOffset"];
        }
        
        layerDepths["Mullion"].Depth = LAYER_DEPTHS["Frame"].Depth + LAYER_CONSTANTS["MullionOffset"];
        layerDepths["Transom"].Depth = LAYER_DEPTHS["Frame"].Depth + LAYER_CONSTANTS["TransomOffset"];
    }

    /// <summary>
    /// Parses WMPC data from SVG element attributes
    /// </summary>
    private WmpcData? ParseWmpcData(XmlElement element)
    {
        var wmpc = element.GetAttribute("wmpc");
        if (string.IsNullOrEmpty(wmpc)) return null;

        var parts = wmpc.Split('~');
        return new WmpcData
        {
            FrameNo = parts.Length > 0 ? parts[0] : "0",
            SashID = parts.Length > 1 ? parts[1] : "0",
            GlassSequenceID = parts.Length > 2 ? parts[2] : "0",
            PieceID = parts.Length > 3 ? parts[3] : "0",
            PositionCode = parts.Length > 4 ? parts[4] : ""
        };
    }

    /// <summary>
    /// Determines the layer key for an SVG element based on ID and WMPC data
    /// </summary>
    private string GetLayerKey(SvgElement element)
    {
        var layerId = element.Id?.ToLower() ?? "";
        
        // First, try to parse WMPC data for accurate classification (matches frontend logic)
        if (!string.IsNullOrEmpty(element.Id))
        {
            try
            {
                var doc = new XmlDocument();
                // Create a simple XML structure to parse the element
                var xmlString = $"<element id=\"{element.Id}\" wmpc=\"{element.GetAttribute("wmpc")}\" />";
                doc.LoadXml(xmlString);
                var xmlElement = doc.DocumentElement;
                
                if (xmlElement != null)
                {
                    var wmpcData = ParseWmpcData(xmlElement);
                    if (wmpcData?.PositionCode?.Length > 0)
                    {
                        var positionCodeFirstChar = wmpcData.PositionCode[0];
                        if (positionCodeFirstChar == 'S')
                        {
                            return "Sash";
                        }
                        else if (positionCodeFirstChar == 'F')
                        {
                            return "Frame";
                        }
                        else if (positionCodeFirstChar == 'G')
                        {
                            return "Glass";
                        }
                        else if (positionCodeFirstChar == 'M')
                        {
                            return "Mullion";
                        }
                        else if (positionCodeFirstChar == 'T')
                        {
                            return "Transom";
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogDebug($"Error parsing WMPC data for element {element.Id}: {ex.Message}");
            }
        }

        // Classify based on ID patterns and colors
        if (layerId.Contains("glass") || layerId.Contains("glazing") || layerId.Contains("pane")) return "Glass";
        if (layerId.Contains("sash")) return "Sash";
        if (layerId.Contains("profile") || layerId.Contains("frame")) return "Frame";
        if (layerId.Contains("mullion")) return "Mullion";
        if (layerId.Contains("transom")) return "Transom";
        if (layerId.Contains("polygon") || layerId.Contains("path")) return "Polygon";

        // Classify based on color - light blue/cyan elements are likely glass
        if (element.Fill == "#4CC9F0" || element.Fill == "#00BFFF" || element.Fill == "#0FF" || 
            element.Fill.Contains("4CC9F0") || element.Fill.Contains("00BFFF"))
        {
            return "Glass";
        }

        return "Default";
    }

    /// <summary>
    /// Calculates the center Z position for a layer based on its depth and position in the stack
    /// MATCHES FRONTEND LOGIC EXACTLY: Same arithmetic as frontend's getLayerCenterZ()
    /// </summary>
    private float GetLayerCenterZ(string layerKey, Dictionary<string, LayerDepth> layerDepths)
    {
        // Match frontend logic exactly for proper layer positioning
        var frame = layerDepths["Frame"].Depth;
        var sash = layerDepths["Sash"].Depth;
        var glass = layerDepths["Glass"].Depth;
        var poly = layerDepths["Polygon"].Depth;

        // Same arithmetic as frontend's getLayerCenterZ()
        return layerKey switch
        {
            "Frame" or "Transom" or "Mullion" => frame / 2,
            "Sash" => (frame - sash) / 2 + sash / 2,
            "Glass" => (frame - sash) / 2 + (sash - glass) / 2 + glass / 2,
            "Polygon" => (frame - sash) / 2 + (sash - glass) / 2 + glass + poly / 2,
            _ => 0
        };
    }

    /// <summary>
    /// Enhanced mesh generation with layer depth system
    /// </summary>
    private void ProcessElementWithLayerDepth(SvgElement element, List<Vector3> allVertices, List<int> allIndices, 
        List<string> elementColors, List<string> elementIds, List<string> elementLayers, string classification, ConversionOptions options)
    {
        // Create layer depths copy for this processing
        var layerDepths = new Dictionary<string, LayerDepth>();
        foreach (var kvp in LAYER_DEPTHS)
        {
            layerDepths[kvp.Key] = new LayerDepth { Depth = kvp.Value.Depth };
        }

        // Determine if sash is on frame (simplified - would need SVG content in real implementation)
        var isSashOnFrame = true; // Default assumption
        AdjustTMDepth(isSashOnFrame, layerDepths);

        // Get layer classification
        var layerKey = GetLayerKey(element);
        var layerSettings = layerDepths.ContainsKey(layerKey) ? layerDepths[layerKey] : layerDepths["Default"];
        var centerZ = GetLayerCenterZ(layerKey, layerDepths);

        // Determine if element has fill and stroke
        var hasFill = !string.IsNullOrEmpty(element.Fill) && 
                     element.Fill != "none" && 
                     element.FillOpacity > 0;
        var hasStroke = !string.IsNullOrEmpty(element.Stroke) && 
                       element.Stroke != "none" && 
                       element.StrokeOpacity > 0;

        // Process fill mesh using ExtrudeGeometry equivalent
        if (hasFill)
        {
            var fillColor = GetElementColor(element, useStroke: false, _svgParser.GetGradientDefinitions());
            _logger.LogInformation($"Processing FILL for element {element.Id} with color {fillColor} (layer: {layerKey}, depth: {layerSettings.Depth}, centerZ: {centerZ})");
            
            if (!ShouldSkipElement(element, fillColor))
            {
                // Use enhanced shape processing like SVGLoader.createShapes()
                var shapes = CreateShapesFromElement(element);
                foreach (var shape in shapes)
                {
                    // Determine tessellation based on whether the shape contains curves (like frontend)
                    var hasCurves = HasCurvesInShape(shape);
                    var tessellation = hasCurves ? 200 : 50; // Increase tessellation for much smoother geometry
                    
                    // Get points with adaptive tessellation
                    var points = GetShapePoints(shape, tessellation);
                    
                    // Use CreateExtrudedMesh (ExtrudeGeometry equivalent)
                    // Note: This method is not currently used, but keeping for potential future use
                    // CreateExtrudedMesh(points, layerSettings.Depth, centerZ, fillColor, element.Id, allVertices, allIndices, elementColors, elementIds);
                }
            }
        }

        // Process stroke mesh with minimal depth
        if (hasStroke)
        {
            var strokeColor = GetElementColor(element, useStroke: true, _svgParser.GetGradientDefinitions());
            _logger.LogInformation($"Processing STROKE for element {element.Id} with color {strokeColor} (layer: {layerKey}, depth: {layerSettings.Depth}, centerZ: {centerZ})");
            
            if (!ShouldSkipElement(element, strokeColor))
            {
                var strokePoints = element.ToStrokePoints(options.GenerateUVCoordinates ? 100 : 100);
                var strokeExtrusionDepth = Math.Min(layerSettings.Depth * 0.1f, 0.5f);
                // Use CreateExtrudedMesh for stroke processing too
                CreateExtrudedMesh(strokePoints, strokeExtrusionDepth, centerZ + 0.01f, strokeColor, element.Id + "_Stroke", allVertices, allIndices, elementColors, elementIds, elementLayers, classification);
            }
        }
    }

    /// <summary>
    /// Processes SvgPath elements with proper classification and layer depth
    /// Uses improved extrusion algorithm similar to Three.js ExtrudeGeometry
    /// </summary>
    private void ProcessPathWithClassification(SvgPath path, LayerDepth layerDepth, float centerZ, string elementColor, string elementId,
        List<Vector3> allVertices, List<int> allIndices, List<string> elementColors, List<string> elementIds, List<string> elementLayers, string classification)
    {
        try
        {
            _logger.LogDebug($"Processing SvgPath: {path.Id}");
            
            // Convert path to points (similar to frontend SVGLoader.createShapes)
            var points = path.ToPoints(50); // Use higher resolution for paths
            
            if (points.Count >= 3)
            {
                // Use improved extrusion algorithm similar to Three.js ExtrudeGeometry
                CreateExtrudedMesh(points, layerDepth.Depth, centerZ, elementColor, elementId, allVertices, allIndices, elementColors, elementIds, elementLayers, classification);
            }
            else
            {
                _logger.LogWarning($"SvgPath {path.Id} has insufficient points: {points.Count}");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Failed to process SvgPath {path.Id}: {ex.Message}");
        }
    }

    /// <summary>
    /// Processes SvgText elements with proper classification
    /// </summary>
    private void ProcessTextWithClassification(SvgText text, string elementColor, string elementId,
        List<Vector3> allVertices, List<int> allIndices, List<string> elementColors, List<string> elementIds, List<string> elementLayers, string classification)
    {
        try
        {
            _logger.LogDebug($"Processing SvgText: {text.Id}");
            
            // Skip text elements that are likely dimension labels or unwanted text
            if (ShouldSkipTextElement(text))
            {
                _logger.LogDebug($"Skipping text element: {text.Id}");
                return;
            }
            
            // Convert text to points (simplified - could be enhanced with actual text rendering)
            var points = text.ToPoints(8);
            
            if (points.Count >= 3)
            {
                // Use minimal depth for text elements
                var textDepth = new LayerDepth { Depth = 0.1f };
                // Use CreateExtrudedMesh for text processing too
                CreateExtrudedMesh(points, textDepth.Depth, 0, elementColor, text.Id + "_Text", allVertices, allIndices, elementColors, elementIds, elementLayers, classification);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Failed to process SvgText {text.Id}: {ex.Message}");
        }
    }

    /// <summary>
    /// Determines if a text element should be skipped
    /// </summary>
    private bool ShouldSkipTextElement(SvgText text)
    {
        if (string.IsNullOrEmpty(text.Id))
            return true;
            
        var id = text.Id.ToLower();
        
        // Skip dimension text and other unwanted text elements
        var skipPatterns = new[]
        {
            "horDims", "verDims", "viewFromText", "salesLineItem",
            "dimension", "measurement", "label"
        };
        
        return skipPatterns.Any(pattern => id.Contains(pattern));
    }


    /// <summary>
    /// Creates an extruded mesh using NetTopologySuite (equivalent to Three.js ExtrudeGeometry)
    /// ADVANCED: Uses NetTopologySuite for sophisticated geometry operations
    /// </summary>
    private void CreateExtrudedMesh(List<Vector2> points, float depth, float centerZ, string color, string elementId,
        List<Vector3> allVertices, List<int> allIndices, List<string> elementColors, List<string> elementIds, List<string> elementLayers, string classification)
    {
        _logger.LogInformation($"CreateExtrudedMesh called for element {elementId} with {points.Count} points, depth {depth}, centerZ {centerZ}, color {color}");
        
        if (points.Count < 3) 
        {
            _logger.LogWarning($"CreateExtrudedMesh: Element {elementId} has insufficient points ({points.Count}), skipping");
            return;
        }

        try
        {
            // Use NetTopologySuite for advanced geometry operations
            var startIndex = allVertices.Count;
            var halfDepth = depth / 2.0f;
            
            // Convert points to NetTopologySuite coordinates
            var coordinates = new Coordinate[points.Count + 1]; // +1 to close the ring
            for (int i = 0; i < points.Count; i++)
            {
                coordinates[i] = new Coordinate(points[i].X, points[i].Y);
            }
            coordinates[points.Count] = coordinates[0]; // Close the ring
            
            // Create polygon using NetTopologySuite
            var linearRing = new LinearRing(coordinates);
            var polygon = new Polygon(linearRing);
            
            // Triangulate using NetTopologySuite (more robust than our simple method)
            var triangulator = new DelaunayTriangulationBuilder();
            triangulator.SetSites(polygon.Coordinates);
            var triangulation = triangulator.GetTriangles(new GeometryFactory());
            
            // Create front and back face vertices with proper indexing
            var frontStartIndex = allVertices.Count;
            foreach (var point in points)
            {
                allVertices.Add(new Vector3(point.X, point.Y, centerZ + halfDepth));
            }
            
            var backStartIndex = allVertices.Count;
            foreach (var point in points)
            {
                allVertices.Add(new Vector3(point.X, point.Y, centerZ - halfDepth));
            }
            
            // Triangulate front face using NetTopologySuite triangulation
            foreach (var triangle in triangulation)
            {
                var coords = triangle.Coordinates;
                if (coords.Length >= 3)
                {
                    // Find vertex indices for this triangle
                    var indices = new int[3];
                    for (int i = 0; i < 3; i++)
                    {
                        var coord = coords[i];
                        indices[i] = FindVertexIndex(coord, points, frontStartIndex);
                    }
                    
                    // Add front face triangle
                    allIndices.AddRange(indices);
                    
                    // Add back face triangle (reversed winding)
                    allIndices.AddRange(new[] { 
                        indices[2] + points.Count, 
                        indices[1] + points.Count, 
                        indices[0] + points.Count 
                    });
                }
            }
            
            // Create side faces (connecting front and back)
            for (int i = 0; i < points.Count; i++)
            {
                int next = (i + 1) % points.Count;
                
                // Create two triangles for each side face
                // Triangle 1: front[i], front[next], back[i]
                allIndices.AddRange(new[] { 
                    frontStartIndex + i, 
                    frontStartIndex + next, 
                    backStartIndex + i 
                });
                
                // Triangle 2: front[next], back[next], back[i]
                allIndices.AddRange(new[] { 
                    frontStartIndex + next, 
                    backStartIndex + next, 
                    backStartIndex + i 
                });
            }
            
            // Add colors and element IDs for all triangles
            var totalTriangles = (allIndices.Count - startIndex) / 3;
            for (int i = 0; i < totalTriangles; i++)
            {
                elementColors.Add(color);
                elementIds.Add(elementId);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning($"NetTopologySuite extrusion failed, falling back to simple method: {ex.Message}");
            _logger.LogWarning($"Exception details: {ex}");
            // Fallback to simple extrusion
            CreateExtrudedMeshSimple(points, depth, centerZ, color, elementId, allVertices, allIndices, elementColors, elementIds, elementLayers, classification);
        }
    }
    
    /// <summary>
    /// Fallback simple extrusion method
    /// </summary>
    private void CreateExtrudedMeshSimple(List<Vector2> points, float depth, float centerZ, string color, string elementId,
        List<Vector3> allVertices, List<int> allIndices, List<string> elementColors, List<string> elementIds, List<string> elementLayers, string classification)
    {
        if (points.Count < 3) return;

        var startIndex = allVertices.Count;
        var halfDepth = depth / 2.0f;
        
        // Create front and back face vertices
        foreach (var point in points)
        {
            allVertices.Add(new Vector3(point.X, point.Y, centerZ + halfDepth));
        }
        
        foreach (var point in points)
        {
            allVertices.Add(new Vector3(point.X, point.Y, centerZ - halfDepth));
        }
        
        // Triangulate front face using existing triangulation method
        var frontTriangles = TriangulatePolygon(points);
        for (int i = 0; i < frontTriangles.Count; i += 3)
        {
            allIndices.AddRange(new[] { 
                startIndex + frontTriangles[i], 
                startIndex + frontTriangles[i + 1], 
                startIndex + frontTriangles[i + 2] 
            });
        }
        
        // Triangulate back face (reversed winding for proper normals)
        for (int i = 0; i < frontTriangles.Count; i += 3)
        {
            allIndices.AddRange(new[] { 
                startIndex + points.Count + frontTriangles[i + 2], 
                startIndex + points.Count + frontTriangles[i + 1], 
                startIndex + points.Count + frontTriangles[i] 
            });
        }
        
        // Create side faces
        for (int i = 0; i < points.Count; i++)
        {
            int next = (i + 1) % points.Count;
            
            allIndices.AddRange(new[] { 
                startIndex + i, 
                startIndex + next, 
                startIndex + points.Count + i 
            });
            
            allIndices.AddRange(new[] { 
                startIndex + next, 
                startIndex + points.Count + next, 
                startIndex + points.Count + i 
            });
        }
        
        // Add colors and element IDs for all triangles
        var trianglesAdded = (allIndices.Count - (allIndices.Count - (frontTriangles.Count + frontTriangles.Count + (points.Count * 2)))) / 3;
        var actualTriangles = (frontTriangles.Count / 3) * 2 + (points.Count * 2); // Front + Back + Side faces
        
        _logger.LogInformation($"CRITICAL FIX: Adding {actualTriangles} triangles for element {elementId}");
        
        for (int i = 0; i < actualTriangles; i++)
        {
            elementColors.Add(color);
            elementIds.Add(elementId);
        }
    }
    
    /// <summary>
    /// Gets appropriate depth for different element types
    /// </summary>
    private float GetElementDepth(SvgElement element, string classification)
    {
        var id = element.Id?.ToLower() ?? "";
        
        // Glass elements should be thinnest
        if (id.Contains("glass") || classification.ToLower().Contains("glass"))
        {
            return 0.0001f; // Ultra-thin for glass
        }
        
        // Text elements should be very thin
        if (id.Contains("text") || classification.ToLower().Contains("text"))
        {
            return 0.0002f; // Very thin for text
        }
        
        // Frame elements can be slightly thicker
        if (id.Contains("frame") || classification.ToLower().Contains("frame"))
        {
            return 0.0005f; // Slightly thicker for frame
        }
        
        // Mullions and transoms
        if (id.Contains("mullion") || id.Contains("transom") || 
            classification.ToLower().Contains("mullion") || classification.ToLower().Contains("transom"))
        {
            return 0.0003f; // Medium thickness for structural elements
        }
        
        // Default thin depth
        return 0.0002f;
    }

    /// <summary>
    /// Extracts points from SVG path (simplified implementation)
    /// </summary>
    private List<Vector2> ExtractPathPoints(SvgPath path)
    {
        var points = new List<Vector2>();
        
        try
        {
            // Simple path parsing - extract basic points
            var pathData = path.PathData;
            if (pathData != null)
            {
                // For now, create a simple rectangle (path bounds not available)
                // Use a default size for paths
                points = new List<Vector2>
                {
                    new Vector2(0, 0),
                    new Vector2(20, 0),
                    new Vector2(20, 20),
                    new Vector2(0, 20)
                };
            }
            
            // If no points extracted, create a simple rectangle
            if (points.Count < 3)
            {
                points = new List<Vector2>
                {
                    new Vector2(0, 0),
                    new Vector2(10, 0),
                    new Vector2(10, 10),
                    new Vector2(0, 10)
                };
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning($"Failed to extract path points: {ex.Message}");
            // Fallback to simple rectangle
            points = new List<Vector2>
            {
                new Vector2(0, 0),
                new Vector2(10, 0),
                new Vector2(10, 10),
                new Vector2(0, 10)
            };
        }
        
        return points;
    }

    /// <summary>
    /// Finds the vertex index for a coordinate in the points list
    /// </summary>
    private int FindVertexIndex(Coordinate coord, List<Vector2> points, int startIndex)
    {
        for (int i = 0; i < points.Count; i++)
        {
            if (Math.Abs(points[i].X - coord.X) < 0.001f && Math.Abs(points[i].Y - coord.Y) < 0.001f)
            {
                return startIndex + i;
            }
        }
        return startIndex; // Fallback to first vertex
    }


    #endregion
}