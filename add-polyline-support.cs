// Add Polyline support to SvgElement.cs

/// <summary>
/// Represents an SVG polyline element
/// </summary>
public class SvgPolyline : SvgElement
{
    public List<Vector2> Points { get; set; } = new List<Vector2>();

    public override List<Vector2> ToPoints(int resolution = 2)
    {
        // Polyline is already a sequence of connected points
        // For 3D extrusion, we need to close the shape or handle as stroke
        var points = new List<Vector2>(Points);
        
        // If we want to create a filled shape, we could close it
        // For now, treating as open path
        return points;
    }
}

// Add to SvgParserService.cs ProcessElementAsync method:

case "polyline":
    var polyline = ParsePolyline(element, transform);
    if (polyline != null) 
    {
        elements.Add(polyline);
        _logger.LogDebug($"Added polyline: {polyline.Points.Count} points");
    }
    break;

// Add ParsePolyline method to SvgParserService.cs:

private SvgPolyline? ParsePolyline(XElement element, Matrix3x2 transform)
{
    try
    {
        var pointsAttr = element.Attribute("points")?.Value;
        if (string.IsNullOrEmpty(pointsAttr))
            return null;

        var polyline = new SvgPolyline
        {
            Id = GetStringAttribute(element, "id", ""),
            Fill = GetStringAttribute(element, "fill", "black"),
            Stroke = GetStringAttribute(element, "stroke", "none"),
            StrokeWidth = GetFloatAttribute(element, "stroke-width", 1.0f),
            Transform = transform,
            Points = ParsePointsData(pointsAttr)
        };

        return polyline;
    }
    catch (Exception ex)
    {
        _logger.LogWarning(ex, $"Failed to parse polyline element");
        return null;
    }
}
