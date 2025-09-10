using SvgToGlbConverter.Api.Models;
using SvgToGlbConverter.Api.Services;
using System.Numerics;

namespace SvgToGlbConverter.Api.Services;

/// <summary>
/// Service interface for exporting meshes to GLB format
/// </summary>
public interface IGlbExporterService
{
    /// <summary>
    /// Export mesh data to GLB format
    /// </summary>
    /// <param name="meshData">3D mesh data</param>
    /// <param name="fileName">Output file name</param>
    /// <param name="materialColor">Optional material color</param>
    /// <param name="glassColor">Glass color override</param>
    /// <param name="frameColor">Frame color override</param>
    /// <returns>GLB file as byte array</returns>
    Task<byte[]> ExportToGlbAsync(MeshData meshData, string fileName, string? materialColor = null, string? glassColor = null, string? frameColor = null);

    /// <summary>
    /// Create basic material for the mesh
    /// </summary>
    /// <param name="color">Material color in hex format</param>
    /// <returns>Material configuration</returns>
    MaterialConfig CreateMaterial(string? color = null);

    /// <summary>
    /// Validate mesh data before export
    /// </summary>
    /// <param name="meshData">Mesh data to validate</param>
    /// <returns>Validation result</returns>
    ValidationResult ValidateMeshData(MeshData meshData);
}

/// <summary>
/// Material configuration
/// </summary>
public class MaterialConfig
{
    public Vector3 BaseColor { get; set; } = new Vector3(0.8f, 0.8f, 0.8f);
    public float Metallic { get; set; } = 0.0f;
    public float Roughness { get; set; } = 0.5f;
    public string Name { get; set; } = "DefaultMaterial";
}

/// <summary>
/// Validation result
/// </summary>
public class ValidationResult
{
    public bool IsValid { get; set; }
    public List<string> Errors { get; set; } = new List<string>();
    public List<string> Warnings { get; set; } = new List<string>();
}