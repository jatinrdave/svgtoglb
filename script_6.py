# 2. MeshGeneratorService.cs
mesh_generator_service_content = '''using System.Numerics;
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

        foreach (var element in elements)
        {
            try
            {
                // Convert SVG element to 2D points
                var points = element.ToPoints(options.GenerateUVCoordinates ? 32 : 16);
                if (points.Count < 3) continue;

                // Apply transform if needed
                points = ApplyTransform(points, element.Transform);

                // Generate 3D mesh from 2D points
                var (vertices, indices) = ExtrudeShape(points, extrusionDepth);

                // Offset indices for the current mesh part
                var indexOffset = allVertices.Count;
                var offsetIndices = indices.Select(i => i + indexOffset).ToList();

                allVertices.AddRange(vertices);
                allIndices.AddRange(offsetIndices);

                _logger.LogDebug($"Generated mesh for element {element.Id}: {vertices.Count} vertices, {indices.Count / 3} triangles");
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, $"Failed to generate mesh for element {element.Id}");
            }
        }

        meshData.Vertices = allVertices;
        meshData.Indices = allIndices;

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
        var backIndices = TriangulatePolygon(points)
            .Select((idx, i) => i % 3 == 0 ? idx + points.Count : 
                                i % 3 == 1 ? frontIndices[i - 1] + points.Count : 
                                frontIndices[i + 1] + points.Count)
            .ToList();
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

        // Remap indices
        foreach (var index in meshData.Indices)
        {
            var vertex = meshData.Vertices[index];
            newIndices.Add(vertexMap[vertex]);
        }

        _logger.LogInformation($"Mesh optimization: {meshData.Vertices.Count} -> {newVertices.Count} vertices");

        return new MeshData
        {
            Vertices = newVertices,
            Normals = newNormals,
            UVCoordinates = newUVs,
            Indices = newIndices,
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
}'''

with open('MeshGeneratorService.cs', 'w') as f:
    f.write(mesh_generator_service_content)

print("✅ MeshGeneratorService.cs created")