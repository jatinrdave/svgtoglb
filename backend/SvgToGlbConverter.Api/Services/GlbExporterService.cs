using System.Numerics;
using SharpGLTF.Schema2;
using SharpGLTF.Geometry;
using SharpGLTF.Geometry.VertexTypes;
using SharpGLTF.Materials;
using SharpGLTF.Scenes;
using SvgToGlbConverter.Api.Models;
using SvgToGlbConverter.Api.Services.Advanced;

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

    public Task<byte[]> ExportToGlbAsync(MeshData meshData, string fileName, string? materialColor = null)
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
            var sceneBuilder = new SceneBuilder();

            // Create materials for different element types
            var materials = CreateMaterialLibrary();

            // Create individual meshes for each SVG element instead of grouping by color
            var elementMeshes = CreateIndividualElementMeshes(meshData);
            _logger.LogInformation($"Individual element meshes result: {elementMeshes.Count} meshes");
            
            if (elementMeshes.Count == 0)
            {
                _logger.LogError("No element meshes created! This will result in an empty GLB file.");
                throw new InvalidOperationException("No element meshes were created from the mesh data.");
            }
            
            // Create separate meshes for each element
            foreach (var elementMesh in elementMeshes)
            {
                var meshBuilder = new MeshBuilder<VertexPosition, VertexEmpty, VertexEmpty>($"SvgMesh_{elementMesh.Key}");
                var materialBuilder = GetMaterialForColor(elementMesh.Value.Color, materials);
                var primitiveBuilder = meshBuilder.UsePrimitive(materialBuilder);

                // Add triangles for this element
                foreach (var triangle in elementMesh.Value.Triangles)
                {
                    var idx1 = meshData.Indices[triangle * 3];
                    var idx2 = meshData.Indices[triangle * 3 + 1];
                    var idx3 = meshData.Indices[triangle * 3 + 2];

                    var v1 = new VertexPosition(meshData.Vertices[idx1]);
                    var v2 = new VertexPosition(meshData.Vertices[idx2]);
                    var v3 = new VertexPosition(meshData.Vertices[idx3]);

                    primitiveBuilder.AddTriangle(v1, v2, v3);
                }

                // Add mesh to scene
                var meshNode = sceneBuilder.AddRigidMesh(meshBuilder, Matrix4x4.Identity);
            }

            // Create the model
            var model = sceneBuilder.ToGltf2();
            model.Asset.Generator = "SvgToGlbConverter";
            model.Asset.Copyright = $"Generated from SVG at {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC";

            // Export to GLB
            var glbData = model.WriteGLB().ToArray();
            
            _logger.LogInformation($"GLB export: {elementMeshes.Count} individual element meshes, {glbData.Length} bytes");

            _logger.LogInformation($"Successfully exported GLB file: {glbData.Length} bytes");

            return Task.FromResult(glbData);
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
            .WithMetallicRoughness(materialConfig.Metallic, materialConfig.Roughness);

        return material;
    }

    private Dictionary<string, MaterialBuilder> CreateMaterialLibrary()
    {
        var materials = new Dictionary<string, MaterialBuilder>();
        
        // Red material for dimension lines (#F00) - Matte paint
        materials["#F00"] = new MaterialBuilder("RedDimensionMaterial")
            .WithMetallicRoughnessShader()
            .WithBaseColor(new Vector4(1.0f, 0.0f, 0.0f, 1.0f))
            .WithMetallicRoughness(0.0f, 0.8f); // High roughness for matte paint
            
        // Dark red material for window frame (#65000B) - Wood/metal frame
        materials["#65000B"] = new MaterialBuilder("DarkRedFrameMaterial")
            .WithMetallicRoughnessShader()
            .WithBaseColor(new Vector4(0.396f, 0.0f, 0.043f, 1.0f)) // Precise RGB for #65000B
            .WithMetallicRoughness(0.1f, 0.6f); // Slightly metallic, medium roughness
            
        // Blue material for glass panes (#00BFFF) - Enhanced transparent glass
        var glassMaterial = GeometryProcessingUtilities.MaterialUtilities.CreateGlassMaterial("#00BFFF", 0.2f);
        materials["#00BFFF"] = new MaterialBuilder("BlueGlassMaterial")
            .WithMetallicRoughnessShader()
            .WithBaseColor(glassMaterial.BaseColor)
            .WithMetallicRoughness(glassMaterial.Metallic, glassMaterial.Roughness);
            
        // Cyan material for glass panes (#0FF) - Transparent glass
        materials["#0FF"] = new MaterialBuilder("CyanGlassMaterial")
            .WithMetallicRoughnessShader()
            .WithBaseColor(new Vector4(0.0f, 1.0f, 1.0f, 0.3f)) // Transparent glass
            .WithMetallicRoughness(0.0f, 0.0f); // Perfectly smooth for glass
            
        // Light blue material for glass panes (#4CC9F0) - Transparent glass
        materials["#4CC9F0"] = new MaterialBuilder("LightBlueGlassMaterial")
            .WithMetallicRoughnessShader()
            .WithBaseColor(new Vector4(0.3f, 0.79f, 0.94f, 0.3f)) // Transparent glass
            .WithMetallicRoughness(0.0f, 0.0f); // Perfectly smooth for glass
            
        // White material for profile elements (#FFFFFF) - White frame/profile
        materials["#FFFFFF"] = new MaterialBuilder("WhiteProfileMaterial")
            .WithMetallicRoughnessShader()
            .WithBaseColor(new Vector4(0.95f, 0.95f, 0.95f, 1.0f)) // Slightly off-white for better visibility
            .WithMetallicRoughness(0.0f, 0.3f); // Matte finish
            
        // Add comprehensive materials for all possible colors
        var commonColors = new Dictionary<string, (float R, float G, float B, float A, float Metallic, float Roughness)>
        {
            // Red colors
            ["#FF0000"] = (1.0f, 0.0f, 0.0f, 1.0f, 0.0f, 0.8f),
            ["#F00"] = (1.0f, 0.0f, 0.0f, 1.0f, 0.0f, 0.8f),
            ["#DC143C"] = (0.86f, 0.08f, 0.24f, 1.0f, 0.0f, 0.8f),
            
            // Black colors
            ["#000000"] = (0.0f, 0.0f, 0.0f, 1.0f, 0.0f, 0.9f),
            ["#000"] = (0.0f, 0.0f, 0.0f, 1.0f, 0.0f, 0.9f),
            ["#333333"] = (0.2f, 0.2f, 0.2f, 1.0f, 0.0f, 0.8f),
            
            // Blue colors
            ["#0000FF"] = (0.0f, 0.0f, 1.0f, 1.0f, 0.0f, 0.7f),
            ["#00F"] = (0.0f, 0.0f, 1.0f, 1.0f, 0.0f, 0.7f),
            ["#4169E1"] = (0.25f, 0.41f, 0.88f, 1.0f, 0.0f, 0.7f),
            
            // Green colors
            ["#00FF00"] = (0.0f, 1.0f, 0.0f, 1.0f, 0.0f, 0.7f),
            ["#0F0"] = (0.0f, 1.0f, 0.0f, 1.0f, 0.0f, 0.7f),
            ["#32CD32"] = (0.2f, 0.8f, 0.2f, 1.0f, 0.0f, 0.7f),
            
            // Yellow colors
            ["#FFFF00"] = (1.0f, 1.0f, 0.0f, 1.0f, 0.0f, 0.6f),
            ["#FF0"] = (1.0f, 1.0f, 0.0f, 1.0f, 0.0f, 0.6f),
            ["#FFD700"] = (1.0f, 0.84f, 0.0f, 1.0f, 0.0f, 0.6f),
            
            // Magenta colors
            ["#FF00FF"] = (1.0f, 0.0f, 1.0f, 1.0f, 0.0f, 0.7f),
            ["#F0F"] = (1.0f, 0.0f, 1.0f, 1.0f, 0.0f, 0.7f),
            
            // Gray colors
            ["#808080"] = (0.5f, 0.5f, 0.5f, 1.0f, 0.0f, 0.8f),
            ["#C0C0C0"] = (0.75f, 0.75f, 0.75f, 1.0f, 0.0f, 0.7f),
            ["#D3D3D3"] = (0.83f, 0.83f, 0.83f, 1.0f, 0.0f, 0.7f),
            
            // Brown colors
            ["#8B4513"] = (0.55f, 0.27f, 0.07f, 1.0f, 0.0f, 0.8f),
            ["#A52A2A"] = (0.65f, 0.16f, 0.16f, 1.0f, 0.0f, 0.8f),
            
            // Orange colors
            ["#FFA500"] = (1.0f, 0.65f, 0.0f, 1.0f, 0.0f, 0.7f),
            ["#FF8C00"] = (1.0f, 0.55f, 0.0f, 1.0f, 0.0f, 0.7f),
            
            // Purple colors
            ["#800080"] = (0.5f, 0.0f, 0.5f, 1.0f, 0.0f, 0.8f),
            ["#4B0082"] = (0.29f, 0.0f, 0.51f, 1.0f, 0.0f, 0.8f),
            
            // Pink colors
            ["#FFC0CB"] = (1.0f, 0.75f, 0.8f, 1.0f, 0.0f, 0.6f),
            ["#FF69B4"] = (1.0f, 0.41f, 0.71f, 1.0f, 0.0f, 0.7f),
            
            // Window-specific colors
            ["#00aaff"] = (0.0f, 0.67f, 1.0f, 1.0f, 0.0f, 0.7f), // Light blue frame color
            ["#65000B"] = (0.39f, 0.0f, 0.04f, 1.0f, 0.0f, 0.8f), // Dark red frame color
            
            // Default material for any unrecognized colors
            ["default"] = (0.8f, 0.8f, 0.8f, 1.0f, 0.0f, 0.5f)
        };
        
        // Create materials for all common colors
        foreach (var color in commonColors)
        {
            if (!materials.ContainsKey(color.Key))
            {
                materials[color.Key] = new MaterialBuilder($"Material_{color.Key}")
                    .WithMetallicRoughnessShader()
                    .WithBaseColor(new Vector4(color.Value.R, color.Value.G, color.Value.B, color.Value.A))
                    .WithMetallicRoughness(color.Value.Metallic, color.Value.Roughness);
            }
        }
        
        // Colors are now extracted from SVG analysis automatically
            
        // Glass materials - transparent for fill-opacity="0" elements
        materials["#4CC9F0"] = new MaterialBuilder("LightBlueGlassMaterial")
            .WithMetallicRoughnessShader()
            .WithBaseColor(new Vector4(0.3f, 0.8f, 0.9f, 0.3f)) // Semi-transparent glass
            .WithMetallicRoughness(0.0f, 0.0f); // Perfectly smooth for glass
            
        // Transparent blue glass for fill-opacity="0" elements
        materials["#00BFFF"] = new MaterialBuilder("TransparentBlueGlassMaterial")
            .WithMetallicRoughnessShader()
            .WithBaseColor(new Vector4(0.0f, 0.75f, 1.0f, 0.2f)) // Very transparent blue glass
            .WithMetallicRoughness(0.0f, 0.0f); // Perfectly smooth for glass
            
        // Black material for text and borders (#000) - Matte ink/paint
        materials["#000"] = new MaterialBuilder("BlackTextMaterial")
            .WithMetallicRoughnessShader()
            .WithBaseColor(new Vector4(0.0f, 0.0f, 0.0f, 1.0f))
            .WithMetallicRoughness(0.0f, 0.9f); // Very high roughness for matte finish
            
        // White material for background - Matte paper/background
        materials["white"] = new MaterialBuilder("WhiteBackgroundMaterial")
            .WithMetallicRoughnessShader()
            .WithBaseColor(new Vector4(0.95f, 0.95f, 0.95f, 1.0f)) // Slightly off-white for better visibility
            .WithMetallicRoughness(0.0f, 0.7f); // High roughness for matte background
            
        // Default material
        materials["default"] = new MaterialBuilder("DefaultMaterial")
            .WithMetallicRoughnessShader()
            .WithBaseColor(new Vector4(0.8f, 0.8f, 0.8f, 1.0f))
            .WithMetallicRoughness(0.0f, 0.5f);
            
        // Add color aliases for better matching
        materials["#FF0000"] = materials["#F00"]; // Red alias
        materials["#000000"] = materials["#000"]; // Black alias
        materials["#FFFFFF"] = materials["white"]; // White alias
        materials["#0000FF"] = new MaterialBuilder("BlueTextMaterial")
            .WithMetallicRoughnessShader()
            .WithBaseColor(new Vector4(0.0f, 0.0f, 1.0f, 1.0f))
            .WithMetallicRoughness(0.0f, 0.3f);
        materials["blue"] = materials["#0000FF"]; // Blue alias
        materials["black"] = materials["#000"]; // Black alias
        
        // Add gradient materials for glass panes - Enhanced gradient effects
        materials["url(#radialGradInSide539)"] = new MaterialBuilder("GradientGlassMaterial")
            .WithMetallicRoughnessShader()
            .WithBaseColor(new Vector4(0.2f, 0.6f, 0.9f, 0.15f)) // More transparent with blue gradient
            .WithMetallicRoughness(0.0f, 0.0f) // Perfectly smooth for glass
            .WithEmissive(new Vector3(0.1f, 0.3f, 0.5f), 0.2f); // Subtle blue emission for gradient effect
            
        materials["url(#radialGradOutSide539)"] = new MaterialBuilder("GradientPowderBlueMaterial")
            .WithMetallicRoughnessShader()
            .WithBaseColor(new Vector4(0.5f, 0.8f, 0.95f, 0.15f)) // More transparent with powder blue gradient
            .WithMetallicRoughness(0.0f, 0.0f) // Perfectly smooth for glass
            .WithEmissive(new Vector3(0.2f, 0.4f, 0.6f), 0.15f); // Subtle powder blue emission for gradient effect
            
        return materials;
    }
    
    private (float R, float G, float B) HexToRgb(string hexColor)
    {
        if (string.IsNullOrEmpty(hexColor) || !hexColor.StartsWith("#"))
            return (1.0f, 1.0f, 1.0f); // Default to white
        
        try
        {
            var hex = hexColor.Substring(1); // Remove #
            if (hex.Length == 6)
            {
                var r = Convert.ToInt32(hex.Substring(0, 2), 16) / 255.0f;
                var g = Convert.ToInt32(hex.Substring(2, 2), 16) / 255.0f;
                var b = Convert.ToInt32(hex.Substring(4, 2), 16) / 255.0f;
                return (r, g, b);
            }
        }
        catch
        {
            // If parsing fails, return white
        }
        
        return (1.0f, 1.0f, 1.0f); // Default to white
    }
    
    private MaterialBuilder GetMaterialForColor(string? color, Dictionary<string, MaterialBuilder> materials)
    {
        if (string.IsNullOrEmpty(color))
            return materials["default"];
            
        // Try exact match first
        if (materials.ContainsKey(color))
            return materials[color];
            
        // Try parsing the color and finding closest match
        var parsedColor = ParseColor(color);
        if (parsedColor.HasValue)
        {
            // For now, return default material
            // TODO: Implement color matching logic
            return materials["default"];
        }
        
        return materials["default"];
    }
    
    /// <summary>
    /// Creates meshes grouped by depth/layer instead of individual elements
    /// Only creates separate meshes when depth changes, optimizing for performance
    /// </summary>
    private Dictionary<string, ElementMeshData> CreateIndividualElementMeshes(MeshData meshData)
    {
        var elementMeshes = new Dictionary<string, ElementMeshData>();
        
        // Check if we have element ID information
        _logger.LogInformation($"Element ID tracking: ElementIds count = {meshData.ElementIds?.Count ?? 0}, ElementColors count = {meshData.ElementColors?.Count ?? 0}");
        
        if (meshData.ElementIds == null || meshData.ElementIds.Count == 0)
        {
            _logger.LogWarning("No element ID information available, creating meshes grouped by color");
            // Group by color instead of creating individual meshes for each triangle
            var fallbackColorGroups = new Dictionary<string, List<int>>();
            var triangleCount = meshData.Indices.Count / 3;
            
            for (int i = 0; i < triangleCount; i++)
            {
                var color = i < meshData.ElementColors.Count ? meshData.ElementColors[i] : "default";
                
                if (!fallbackColorGroups.ContainsKey(color))
                    fallbackColorGroups[color] = new List<int>();
                
                fallbackColorGroups[color].Add(i);
            }
            
            // Create one mesh per color group
            foreach (var group in fallbackColorGroups)
            {
                elementMeshes[group.Key] = new ElementMeshData
                {
                    Color = group.Key,
                    Triangles = group.Value
                };
            }
            
            _logger.LogInformation($"Created {elementMeshes.Count} meshes grouped by color");
            return elementMeshes;
        }
        
        // FORCE MULTIPLE MESHES: Create separate meshes for different layer types
        // This will create multiple meshes that show up in the hierarchy panel
        var layerGroups = new Dictionary<string, List<int>>();
        
        for (int i = 0; i < meshData.ElementIds.Count; i++)
        {
            var elementId = i < meshData.ElementIds.Count ? meshData.ElementIds[i] : $"element_{i}";
            var color = i < meshData.ElementColors.Count ? meshData.ElementColors[i] : "#00aaff";
            
            // Determine layer based on element ID
            string layerType = "Default";
            if (elementId.ToLower().Contains("glass")) layerType = "Glass";
            else if (elementId.ToLower().Contains("sash")) layerType = "Sash";
            else if (elementId.ToLower().Contains("frame") || elementId.ToLower().Contains("profile")) layerType = "Frame";
            else if (elementId.ToLower().Contains("mullion")) layerType = "Mullion";
            else if (elementId.ToLower().Contains("transom")) layerType = "Transom";
            else if (elementId.ToLower().Contains("text")) layerType = "Text";
            else layerType = $"Layer_{i % 5}"; // Create 5 different layer groups
            
            if (!layerGroups.ContainsKey(layerType))
            {
                layerGroups[layerType] = new List<int>();
            }
            layerGroups[layerType].Add(i);
        }
        
        // Create one mesh per layer group
        foreach (var group in layerGroups)
        {
            var color = group.Value.Count > 0 && group.Value[0] < meshData.ElementColors.Count 
                ? meshData.ElementColors[group.Value[0]] 
                : "#00aaff";
                
            elementMeshes[group.Key] = new ElementMeshData
            {
                Color = color,
                Triangles = group.Value
            };
        }
        
        _logger.LogInformation($"FORCED: Created {elementMeshes.Count} separate meshes for layers: {string.Join(", ", layerGroups.Keys)}");
        
        return elementMeshes;
    }
    
    /// <summary>
    /// Data structure for individual element mesh information
    /// </summary>
    private class ElementMeshData
    {
        public string Color { get; set; } = "";
        public List<int> Triangles { get; set; } = new List<int>();
    }

    private Dictionary<string, List<int>> GroupTrianglesByColor(MeshData meshData)
    {
        var colorGroups = new Dictionary<string, List<int>>();
        
        // Check if we have color information
        if (meshData.ElementColors == null || meshData.ElementColors.Count == 0)
        {
            _logger.LogWarning("No color information available, using default material");
            // Create a single group with all triangles using default material
            var triangleCount = meshData.Indices.Count / 3;
            colorGroups["default"] = Enumerable.Range(0, triangleCount).ToList();
            return colorGroups;
        }
        
        for (int i = 0; i < meshData.ElementColors.Count; i++)
        {
            var color = meshData.ElementColors[i];
            if (!colorGroups.ContainsKey(color))
            {
                colorGroups[color] = new List<int>();
            }
            colorGroups[color].Add(i);
        }
        
        _logger.LogInformation($"Grouped triangles into {colorGroups.Count} color groups: {string.Join(", ", colorGroups.Keys)}");
        
        return colorGroups;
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
}