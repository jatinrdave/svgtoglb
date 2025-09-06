# 4. SvgConverterController.cs
controller_content = '''using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using SvgToGlbConverter.Api.Models;
using SvgToGlbConverter.Api.Services;

namespace SvgToGlbConverter.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SvgConverterController : ControllerBase
{
    private readonly ISvgParserService _svgParser;
    private readonly IMeshGeneratorService _meshGenerator;
    private readonly IGlbExporterService _glbExporter;
    private readonly ILogger<SvgConverterController> _logger;

    public SvgConverterController(
        ISvgParserService svgParser,
        IMeshGeneratorService meshGenerator,
        IGlbExporterService glbExporter,
        ILogger<SvgConverterController> logger)
    {
        _svgParser = svgParser;
        _meshGenerator = meshGenerator;
        _glbExporter = glbExporter;
        _logger = logger;
    }

    /// <summary>
    /// Convert SVG file to GLB format
    /// </summary>
    /// <param name="file">SVG file to convert</param>
    /// <param name="extrusionDepth">Depth of 3D extrusion</param>
    /// <param name="curveResolution">Resolution for curve tessellation</param>
    /// <param name="materialColor">Optional material color in hex format</param>
    /// <param name="scale">Scale factor for the model</param>
    /// <returns>GLB file data</returns>
    [HttpPost("convert")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(ConversionResponse), 200)]
    [ProducesResponseType(typeof(string), 400)]
    [ProducesResponseType(typeof(string), 500)]
    public async Task<IActionResult> ConvertSvgToGlb(
        [FromForm] IFormFile file,
        [FromForm] float extrusionDepth = 1.0f,
        [FromForm] int curveResolution = 10,
        [FromForm] string? materialColor = null,
        [FromForm] float scale = 1.0f)
    {
        var stopwatch = Stopwatch.StartNew();

        try
        {
            // Validate input
            if (file == null || file.Length == 0)
            {
                return BadRequest("No file provided or file is empty");
            }

            if (!file.ContentType.Contains("svg") && !file.FileName.EndsWith(".svg", StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest("File must be an SVG file");
            }

            if (extrusionDepth <= 0)
            {
                return BadRequest("Extrusion depth must be greater than 0");
            }

            if (curveResolution < 3 || curveResolution > 100)
            {
                return BadRequest("Curve resolution must be between 3 and 100");
            }

            _logger.LogInformation($"Starting SVG to GLB conversion for file: {file.FileName}");

            // Read SVG content
            string svgContent;
            using (var reader = new StreamReader(file.OpenReadStream()))
            {
                svgContent = await reader.ReadToEndAsync();
            }

            // Validate SVG format
            if (!_svgParser.IsValidSvg(svgContent))
            {
                return BadRequest("Invalid SVG format");
            }

            // Parse SVG
            var elements = await _svgParser.ParseSvgAsync(svgContent);
            if (elements.Count == 0)
            {
                return BadRequest("No drawable elements found in SVG");
            }

            // Generate conversion options
            var options = new ConversionOptions
            {
                OptimizeMesh = true,
                GenerateNormals = true,
                GenerateUVCoordinates = true,
                SimplificationTolerance = 0.01f
            };

            // Generate 3D mesh
            var meshData = await _meshGenerator.GenerateMeshAsync(elements, extrusionDepth, options);
            
            // Apply scale if specified
            if (scale != 1.0f)
            {
                meshData.Vertices = meshData.Vertices.Select(v => v * scale).ToList();
            }

            // Export to GLB
            var fileName = Path.GetFileNameWithoutExtension(file.FileName) + ".glb";
            var glbData = await _glbExporter.ExportToGlbAsync(meshData, fileName, materialColor);

            stopwatch.Stop();

            // Create response
            var response = new ConversionResponse
            {
                Success = true,
                GlbData = Convert.ToBase64String(glbData),
                FileName = fileName,
                FileSize = glbData.Length,
                ProcessingTimeMs = stopwatch.ElapsedMilliseconds,
                Stats = new ConversionStats
                {
                    ElementsProcessed = elements.Count,
                    VertexCount = meshData.Vertices.Count,
                    TriangleCount = meshData.Indices.Count / 3,
                    BoundingBox = meshData.BoundingBox
                }
            };

            _logger.LogInformation($"Conversion completed successfully in {stopwatch.ElapsedMilliseconds}ms");

            return Ok(response);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid input parameters");
            return BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error during conversion");
            stopwatch.Stop();

            return StatusCode(500, new ConversionResponse
            {
                Success = false,
                ErrorMessage = "An unexpected error occurred during conversion",
                ProcessingTimeMs = stopwatch.ElapsedMilliseconds
            });
        }
    }

    /// <summary>
    /// Convert SVG content provided as JSON to GLB format
    /// </summary>
    /// <param name="request">Conversion request with SVG content</param>
    /// <returns>GLB file data</returns>
    [HttpPost("convert-content")]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(ConversionResponse), 200)]
    [ProducesResponseType(typeof(string), 400)]
    [ProducesResponseType(typeof(string), 500)]
    public async Task<IActionResult> ConvertSvgContentToGlb([FromBody] ConversionRequest request)
    {
        var stopwatch = Stopwatch.StartNew();

        try
        {
            // Validate input
            if (string.IsNullOrWhiteSpace(request.SvgContent))
            {
                return BadRequest("SVG content is required");
            }

            if (request.ExtrusionDepth <= 0)
            {
                return BadRequest("Extrusion depth must be greater than 0");
            }

            _logger.LogInformation("Starting SVG content to GLB conversion");

            // Validate SVG format
            if (!_svgParser.IsValidSvg(request.SvgContent))
            {
                return BadRequest("Invalid SVG format");
            }

            // Parse SVG
            var elements = await _svgParser.ParseSvgAsync(request.SvgContent);
            if (elements.Count == 0)
            {
                return BadRequest("No drawable elements found in SVG");
            }

            // Generate conversion options
            var options = new ConversionOptions
            {
                OptimizeMesh = true,
                GenerateNormals = request.GenerateBackFaces,
                GenerateUVCoordinates = true,
                SimplificationTolerance = 0.01f
            };

            // Generate 3D mesh
            var meshData = await _meshGenerator.GenerateMeshAsync(elements, request.ExtrusionDepth, options);
            
            // Apply scale if specified
            if (request.Scale != 1.0f)
            {
                meshData.Vertices = meshData.Vertices.Select(v => v * request.Scale).ToList();
            }

            // Export to GLB
            var glbData = await _glbExporter.ExportToGlbAsync(meshData, request.FileName, request.MaterialColor);

            stopwatch.Stop();

            // Create response
            var response = new ConversionResponse
            {
                Success = true,
                GlbData = Convert.ToBase64String(glbData),
                FileName = request.FileName,
                FileSize = glbData.Length,
                ProcessingTimeMs = stopwatch.ElapsedMilliseconds,
                Stats = new ConversionStats
                {
                    ElementsProcessed = elements.Count,
                    VertexCount = meshData.Vertices.Count,
                    TriangleCount = meshData.Indices.Count / 3,
                    BoundingBox = meshData.BoundingBox
                }
            };

            _logger.LogInformation($"Content conversion completed successfully in {stopwatch.ElapsedMilliseconds}ms");

            return Ok(response);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid input parameters");
            return BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error during conversion");
            stopwatch.Stop();

            return StatusCode(500, new ConversionResponse
            {
                Success = false,
                ErrorMessage = "An unexpected error occurred during conversion",
                ProcessingTimeMs = stopwatch.ElapsedMilliseconds
            });
        }
    }

    /// <summary>
    /// Get information about an SVG file without converting it
    /// </summary>
    /// <param name="file">SVG file to analyze</param>
    /// <returns>SVG information</returns>
    [HttpPost("analyze")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(object), 200)]
    [ProducesResponseType(typeof(string), 400)]
    public async Task<IActionResult> AnalyzeSvg([FromForm] IFormFile file)
    {
        try
        {
            if (file == null || file.Length == 0)
            {
                return BadRequest("No file provided or file is empty");
            }

            if (!file.ContentType.Contains("svg") && !file.FileName.EndsWith(".svg", StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest("File must be an SVG file");
            }

            // Read SVG content
            string svgContent;
            using (var reader = new StreamReader(file.OpenReadStream()))
            {
                svgContent = await reader.ReadToEndAsync();
            }

            // Validate and parse SVG
            if (!_svgParser.IsValidSvg(svgContent))
            {
                return BadRequest("Invalid SVG format");
            }

            var dimensions = await _svgParser.GetSvgDimensionsAsync(svgContent);
            var elements = await _svgParser.ParseSvgAsync(svgContent);

            var result = new
            {
                fileName = file.FileName,
                fileSize = file.Length,
                dimensions = new
                {
                    width = dimensions.Width,
                    height = dimensions.Height,
                    hasViewBox = dimensions.HasViewBox,
                    viewBox = dimensions.HasViewBox ? new
                    {
                        x = dimensions.ViewBoxX,
                        y = dimensions.ViewBoxY,
                        width = dimensions.ViewBoxWidth,
                        height = dimensions.ViewBoxHeight
                    } : null
                },
                elements = new
                {
                    total = elements.Count,
                    byType = elements.GroupBy(e => e.GetType().Name)
                                  .Select(g => new { type = g.Key, count = g.Count() })
                                  .ToList()
                }
            };

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error analyzing SVG file");
            return BadRequest("Error analyzing SVG file");
        }
    }
}'''

with open('SvgConverterController.cs', 'w') as f:
    f.write(controller_content)

print("✅ SvgConverterController.cs created")

print("\n🎉 Backend C# code completed!")
print("✅ All backend files created:")
print("  - Project files: SvgToGlbConverter.Api.csproj, Program.cs")
print("  - Models: SvgElement.cs, SvgPath.cs, ConversionRequest.cs, ConversionResponse.cs")
print("  - Interfaces: ISvgParserService.cs, IMeshGeneratorService.cs, IGlbExporterService.cs")
print("  - Services: SvgParserService.cs, MeshGeneratorService.cs, GlbExporterService.cs")
print("  - Controller: SvgConverterController.cs")