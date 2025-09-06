# 3. GlbExporterService.cs
glb_exporter_service_content = '''using System.Numerics;
using SharpGLTF.Schema2;
using SharpGLTF.Geometry;
using SharpGLTF.Geometry.VertexTypes;
using SharpGLTF.Materials;
using SvgToGlbConverter.Api.Models;

namespace SvgToGlbConverter.Api.Services;

/// <summary>
/// Service for exporting 3D meshes to GLB format using SharpGLTF
/// </summary>
public class GlbExporterService : IGlbExporterService
{
    private readonly ILogger<GlbExporterService> _logger;

    public GlbExporterService(ILogger<GlbExporterService> logger)
    {
        _logger = logger;
    }

    public async Task<byte[]> ExportToGlbAsync(MeshData meshData, string fileName, string? materialColor = null)
    {
        try
        {
            // Validate mesh data
            var validation = ValidateMeshData(meshData);
            if (!validation.IsValid)
            {
                throw new ArgumentException($"Invalid mesh data: {string.Join(", ", validation.Errors)}");
            }

            // Create the glTF scene
            var sceneBuilder = new Scenes.SceneBuilder();
            
            // Create material
            var materialBuilder = CreateMaterialBuilder(materialColor);
            
            // Create mesh builder
            var meshBuilder = new MeshBuilder<VertexPosition, VertexEmpty, VertexEmpty>("SvgMesh");
            var primitiveBuilder = meshBuilder.UsePrimitive(materialBuilder);

            // Add vertices and triangles
            for (int i = 0; i < meshData.Indices.Count; i += 3)
            {
                var idx1 = meshData.Indices[i];
                var idx2 = meshData.Indices[i + 1];
                var idx3 = meshData.Indices[i + 2];

                var v1 = new VertexPosition(meshData.Vertices[idx1]);
                var v2 = new VertexPosition(meshData.Vertices[idx2]);
                var v3 = new VertexPosition(meshData.Vertices[idx3]);

                primitiveBuilder.AddTriangle(v1, v2, v3);
            }

            // Add mesh to scene
            var meshNode = sceneBuilder.AddRigidMesh(meshBuilder, Matrix4x4.Identity);
            meshNode.Name = "SvgModel";

            // Create the model
            var model = sceneBuilder.ToGltf2();
            model.Asset.Generator = "SvgToGlbConverter";
            model.Asset.Copyright = $"Generated from SVG at {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC";

            // Export to GLB
            using var memoryStream = new MemoryStream();
            model.SaveGLB(memoryStream);
            var glbData = memoryStream.ToArray();

            _logger.LogInformation($"Successfully exported GLB file: {glbData.Length} bytes");

            return glbData;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to export mesh to GLB format");
            throw;
        }
    }

    public MaterialConfig CreateMaterial(string? color = null)
    {
        var baseColor = ParseColor(color) ?? new Vector3(0.8f, 0.8f, 0.8f);
        
        return new MaterialConfig
        {
            BaseColor = baseColor,
            Metallic = 0.0f,
            Roughness = 0.5f,
            Name = "SvgMaterial"
        };
    }

    public ValidationResult ValidateMeshData(MeshData meshData)
    {
        var result = new ValidationResult { IsValid = true };

        if (meshData.Vertices.Count == 0)
        {
            result.IsValid = false;
            result.Errors.Add("Mesh has no vertices");
        }

        if (meshData.Indices.Count == 0)
        {
            result.IsValid = false;
            result.Errors.Add("Mesh has no indices");
        }

        if (meshData.Indices.Count % 3 != 0)
        {
            result.IsValid = false;
            result.Errors.Add("Index count must be divisible by 3 (triangles)");
        }

        // Check for out-of-bounds indices
        var maxIndex = meshData.Vertices.Count - 1;
        foreach (var index in meshData.Indices)
        {
            if (index < 0 || index > maxIndex)
            {
                result.IsValid = false;
                result.Errors.Add($"Index {index} is out of bounds (vertex count: {meshData.Vertices.Count})");
                break;
            }
        }

        // Check for degenerate triangles
        int degenerateCount = 0;
        for (int i = 0; i < meshData.Indices.Count; i += 3)
        {
            var v1 = meshData.Vertices[meshData.Indices[i]];
            var v2 = meshData.Vertices[meshData.Indices[i + 1]];
            var v3 = meshData.Vertices[meshData.Indices[i + 2]];

            if (Vector3.Distance(v1, v2) < 1e-6 || 
                Vector3.Distance(v2, v3) < 1e-6 || 
                Vector3.Distance(v3, v1) < 1e-6)
            {
                degenerateCount++;
            }
        }

        if (degenerateCount > 0)
        {
            result.Warnings.Add($"Found {degenerateCount} degenerate triangles");
        }

        // Check normal count
        if (meshData.Normals.Count > 0 && meshData.Normals.Count != meshData.Vertices.Count)
        {
            result.Warnings.Add($"Normal count ({meshData.Normals.Count}) doesn't match vertex count ({meshData.Vertices.Count})");
        }

        // Check UV coordinate count
        if (meshData.UVCoordinates.Count > 0 && meshData.UVCoordinates.Count != meshData.Vertices.Count)
        {
            result.Warnings.Add($"UV coordinate count ({meshData.UVCoordinates.Count}) doesn't match vertex count ({meshData.Vertices.Count})");
        }

        return result;
    }

    private MaterialBuilder CreateMaterialBuilder(string? color)
    {
        var materialConfig = CreateMaterial(color);
        
        var material = new MaterialBuilder(materialConfig.Name)
            .WithMetallicRoughnessShader()
            .WithBaseColor(new Vector4(materialConfig.BaseColor, 1.0f))
            .WithMetallicFactor(materialConfig.Metallic)
            .WithRoughnessFactor(materialConfig.Roughness);

        return material;
    }

    private Vector3? ParseColor(string? colorString)
    {
        if (string.IsNullOrEmpty(colorString)) return null;

        try
        {
            // Remove # prefix if present
            if (colorString.StartsWith("#"))
                colorString = colorString.Substring(1);

            // Parse hex color
            if (colorString.Length == 6)
            {
                var r = int.Parse(colorString.Substring(0, 2), System.Globalization.NumberStyles.HexNumber) / 255f;
                var g = int.Parse(colorString.Substring(2, 2), System.Globalization.NumberStyles.HexNumber) / 255f;
                var b = int.Parse(colorString.Substring(4, 2), System.Globalization.NumberStyles.HexNumber) / 255f;
                
                return new Vector3(r, g, b);
            }

            // Parse named colors (basic implementation)
            return colorString.ToLower() switch
            {
                "red" => new Vector3(1, 0, 0),
                "green" => new Vector3(0, 1, 0),
                "blue" => new Vector3(0, 0, 1),
                "white" => new Vector3(1, 1, 1),
                "black" => new Vector3(0, 0, 0),
                "yellow" => new Vector3(1, 1, 0),
                "magenta" => new Vector3(1, 0, 1),
                "cyan" => new Vector3(0, 1, 1),
                _ => null
            };
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, $"Failed to parse color: {colorString}");
            return null;
        }
    }
}'''

with open('GlbExporterService.cs', 'w') as f:
    f.write(glb_exporter_service_content)

print("✅ GlbExporterService.cs created")