using SvgToGlbConverter.Api.Models;

namespace SvgToGlbConverter.Api.Services;

/// <summary>
/// Service interface for parsing SVG files
/// </summary>
public interface ISvgParserService
{
    /// <summary>
    /// Parse SVG content and extract drawable elements
    /// </summary>
    /// <param name="svgContent">SVG file content as string</param>
    /// <returns>List of parsed SVG elements</returns>
    Task<List<SvgElement>> ParseSvgAsync(string svgContent);

    /// <summary>
    /// Get gradient definitions from the last parsed SVG
    /// </summary>
    /// <returns>Dictionary of gradient definitions</returns>
    Dictionary<string, GradientInfo> GetGradientDefinitions();

    /// <summary>
    /// Validate SVG content format
    /// </summary>
    /// <param name="svgContent">SVG content to validate</param>
    /// <returns>True if valid SVG format</returns>
    bool IsValidSvg(string svgContent);

    /// <summary>
    /// Extract viewBox and dimensions from SVG
    /// </summary>
    /// <param name="svgContent">SVG content</param>
    /// <returns>SVG dimensions and viewBox info</returns>
    Task<SvgDimensions> GetSvgDimensionsAsync(string svgContent);
}

/// <summary>
/// SVG dimensions and viewBox information
/// </summary>
public class SvgDimensions
{
    public float Width { get; set; }
    public float Height { get; set; }
    public float ViewBoxX { get; set; }
    public float ViewBoxY { get; set; }
    public float ViewBoxWidth { get; set; }
    public float ViewBoxHeight { get; set; }
    public bool HasViewBox { get; set; }
}