using System.Xml;
using System.Xml.Linq;
using System.Numerics;
using System.Globalization;
using SvgToGlbConverter.Api.Models;

namespace SvgToGlbConverter.Api.Services;

/// <summary>
/// Service for parsing SVG files and extracting drawable elements
/// </summary>
public class SvgParserService : ISvgParserService
{
    private readonly ILogger<SvgParserService> _logger;
    private readonly Dictionary<string, GradientInfo> _gradientDefinitions = new();

    public SvgParserService(ILogger<SvgParserService> logger)
    {
        _logger = logger;
    }

    public async Task<List<SvgElement>> ParseSvgAsync(string svgContent)
    {
        var elements = new List<SvgElement>();

        try
        {
            _logger.LogDebug($"Parsing SVG content: {svgContent.Substring(0, Math.Min(200, svgContent.Length))}...");
            
            var doc = XDocument.Parse(svgContent);
            var svgElement = doc.Root;

            if (svgElement?.Name.LocalName != "svg")
            {
                _logger.LogError($"Invalid SVG format: root element is '{svgElement?.Name.LocalName}', expected 'svg'");
                throw new ArgumentException("Invalid SVG format: root element is not 'svg'");
            }

            // Get SVG dimensions and viewBox for proper coordinate system handling
            var dimensions = await GetSvgDimensionsAsync(svgContent);
            _logger.LogDebug($"SVG dimensions: {dimensions.Width}x{dimensions.Height}, viewBox: {dimensions.ViewBoxX},{dimensions.ViewBoxY},{dimensions.ViewBoxWidth},{dimensions.ViewBoxHeight}");

            // Create coordinate system transform based on viewBox
            var coordinateTransform = Matrix3x2.Identity;
            if (dimensions.HasViewBox)
            {
                // For percentage dimensions, use viewBox dimensions directly
                var effectiveWidth = dimensions.Width;
                var effectiveHeight = dimensions.Height;
                
                // If width/height are percentages or very small values, use viewBox dimensions
                if (effectiveWidth < 10 || effectiveHeight < 10)
                {
                    effectiveWidth = dimensions.ViewBoxWidth;
                    effectiveHeight = dimensions.ViewBoxHeight;
                    _logger.LogDebug($"Using viewBox dimensions for effective size: {effectiveWidth}x{effectiveHeight}");
                }
                
                // Apply viewBox transformation to normalize coordinates
                var scaleX = effectiveWidth / dimensions.ViewBoxWidth;
                var scaleY = effectiveHeight / dimensions.ViewBoxHeight;
                var translateX = -dimensions.ViewBoxX * scaleX;
                var translateY = -dimensions.ViewBoxY * scaleY;
                
                coordinateTransform = Matrix3x2.CreateScale(scaleX, scaleY) * Matrix3x2.CreateTranslation(translateX, translateY);
                _logger.LogDebug($"Applied coordinate transform: scale({scaleX}, {scaleY}), translate({translateX}, {translateY})");
            }

            _logger.LogDebug($"SVG root element found, processing children. Total children: {svgElement.Elements().Count()}");

            // Process all child elements of the SVG root (the actual drawable elements)
            foreach (var child in svgElement.Elements())
            {
                await ProcessElementAsync(child, elements, coordinateTransform);
            }

            _logger.LogInformation($"Parsed {elements.Count} SVG elements");
        }
        catch (XmlException ex)
        {
            _logger.LogError(ex, "Failed to parse SVG XML");
            throw new ArgumentException("Invalid SVG XML format", ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error parsing SVG");
            throw;
        }

        return elements;
    }

    public Dictionary<string, GradientInfo> GetGradientDefinitions()
    {
        return _gradientDefinitions;
    }

    public bool IsValidSvg(string svgContent)
    {
        try
        {
            var doc = XDocument.Parse(svgContent);
            return doc.Root?.Name.LocalName == "svg";
        }
        catch
        {
            return false;
        }
    }

    public async Task<SvgDimensions> GetSvgDimensionsAsync(string svgContent)
    {
        var doc = XDocument.Parse(svgContent);
        var svgElement = doc.Root!;

        var dimensions = new SvgDimensions();

        // Get width and height
        var widthAttr = svgElement.Attribute("width");
        var heightAttr = svgElement.Attribute("height");

        if (widthAttr != null && heightAttr != null)
        {
            dimensions.Width = ParseLength(widthAttr.Value);
            dimensions.Height = ParseLength(heightAttr.Value);
        }

        // Get viewBox
        var viewBoxAttr = svgElement.Attribute("viewBox");
        if (viewBoxAttr != null)
        {
            var viewBoxValues = viewBoxAttr.Value.Split(new char[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries);
            if (viewBoxValues.Length == 4)
            {
                dimensions.HasViewBox = true;
                dimensions.ViewBoxX = float.Parse(viewBoxValues[0], CultureInfo.InvariantCulture);
                dimensions.ViewBoxY = float.Parse(viewBoxValues[1], CultureInfo.InvariantCulture);
                dimensions.ViewBoxWidth = float.Parse(viewBoxValues[2], CultureInfo.InvariantCulture);
                dimensions.ViewBoxHeight = float.Parse(viewBoxValues[3], CultureInfo.InvariantCulture);

                // If no explicit width/height, use viewBox
                if (dimensions.Width == 0) dimensions.Width = dimensions.ViewBoxWidth;
                if (dimensions.Height == 0) dimensions.Height = dimensions.ViewBoxHeight;
            }
        }

        return dimensions;
    }

    private async Task ProcessElementAsync(XElement element, List<SvgElement> elements, Matrix3x2 parentTransform)
    {
        var transform = GetTransform(element) * parentTransform;
        var elementName = element.Name.LocalName.ToLower();
        
        _logger.LogDebug($"Processing element: {elementName} with transform: {transform}");

        // Check visibility and opacity
        var visibility = GetStringAttribute(element, "visibility", "visible");
        var opacity = GetFloatAttribute(element, "opacity", 1.0f);
        
        _logger.LogDebug($"Element {elementName} - visibility: {visibility}, opacity: {opacity}");
        
        // Skip hidden or fully transparent elements, but still process groups to check children
        bool shouldSkipElement = (visibility == "hidden" || opacity == 0.0f) && elementName != "g";
        
        if (shouldSkipElement)
        {
            _logger.LogDebug($"Skipping {elementName} due to visibility={visibility} or opacity={opacity}");
            return;
        }

        switch (elementName)
        {
            case "rect":
                var rect = ParseRectangle(element, transform);
                if (rect != null) 
                {
                    elements.Add(rect);
                    _logger.LogDebug($"Added rectangle: {rect.Width}x{rect.Height} at ({rect.X},{rect.Y})");
                }
                break;

            case "circle":
                var circle = ParseCircle(element, transform);
                if (circle != null) 
                {
                    elements.Add(circle);
                    _logger.LogDebug($"Added circle: radius {circle.R} at ({circle.Cx},{circle.Cy})");
                }
                break;

            case "ellipse":
                var ellipse = ParseEllipse(element, transform);
                if (ellipse != null) 
                {
                    elements.Add(ellipse);
                    _logger.LogDebug($"Added ellipse: {ellipse.Rx}x{ellipse.Ry} at ({ellipse.Cx},{ellipse.Cy})");
                }
                break;

            case "path":
                var path = ParsePath(element, transform);
                if (path != null) 
                {
                    elements.Add(path);
                    _logger.LogDebug($"Added path: {path.PathData.Substring(0, Math.Min(50, path.PathData.Length))}...");
                }
                break;

            case "line":
                var line = ParseLine(element, transform);
                if (line != null) 
                {
                    elements.Add(line);
                    _logger.LogDebug($"Added line: ({line.X1},{line.Y1}) to ({line.X2},{line.Y2})");
                }
                break;

            case "polygon":
                var polygon = ParsePolygon(element, transform);
                if (polygon != null) 
                {
                    elements.Add(polygon);
                    _logger.LogDebug($"Added polygon with {polygon.Points.Count} points");
                }
                break;

            case "polyline":
                var polyline = ParsePolyline(element, transform);
                if (polyline != null) 
                {
                    elements.Add(polyline);
                    _logger.LogDebug($"Added polyline with {polyline.Points.Count} points");
                }
                break;

            case "text":
                var text = ParseText(element, transform);
                if (text != null) 
                {
                    elements.Add(text);
                    _logger.LogDebug($"Added text: '{text.Text}' at ({text.X},{text.Y})");
                }
                break;

            case "defs":
                // Process definitions for gradients, patterns, etc.
                _logger.LogDebug("Processing defs element");
                await ProcessDefsAsync(element, elements, transform);
                break;

            case "g": // Group element
                _logger.LogDebug($"Processing group with {element.Elements().Count()} children, visibility={visibility}, opacity={opacity}");
                
                // For groups, only skip processing children if the group itself is hidden or transparent
                if (visibility != "hidden" && opacity > 0.0f)
                {
                    // Process children with accumulated transform
                    foreach (var child in element.Elements())
                    {
                        await ProcessElementAsync(child, elements, transform);
                    }
                }
                else
                {
                    _logger.LogDebug($"Skipping group children due to group visibility={visibility} or opacity={opacity}");
                }
                break;

            default:
                _logger.LogDebug($"Skipping unsupported element: {element.Name.LocalName}");
                break;
        }
    }

    private SvgRectangle? ParseRectangle(XElement element, Matrix3x2 transform)
    {
        try
        {
            var x = GetFloatAttribute(element, "x", 0);
            var y = GetFloatAttribute(element, "y", 0);
            var width = GetFloatAttribute(element, "width", 0);
            var height = GetFloatAttribute(element, "height", 0);
            var rx = GetFloatAttribute(element, "rx", 0);
            var ry = GetFloatAttribute(element, "ry", 0);

            if (width <= 0 || height <= 0) return null;

            // Apply transform to position
            var position = Vector2.Transform(new Vector2(x, y), transform);
            
            // Apply transform to dimensions (extract scale factors from transform matrix)
            var scaleX = Math.Sqrt(transform.M11 * transform.M11 + transform.M21 * transform.M21);
            var scaleY = Math.Sqrt(transform.M12 * transform.M12 + transform.M22 * transform.M22);
            var transformedWidth = width * (float)scaleX;
            var transformedHeight = height * (float)scaleY;
            
            _logger.LogDebug($"Rectangle: ({x},{y}) -> ({position.X},{position.Y}), size: {width}x{height} -> {transformedWidth}x{transformedHeight}, transform: {transform}");

            return new SvgRectangle
            {
                Id = GetStringAttribute(element, "id", ""),
                X = position.X,
                Y = position.Y,
                Width = transformedWidth,
                Height = transformedHeight,
                Rx = rx * (float)scaleX,
                Ry = ry * (float)scaleY,
                Fill = GetStringAttribute(element, "fill", "black"),
                Stroke = GetStringAttribute(element, "stroke", "none"),
                StrokeWidth = GetFloatAttribute(element, "stroke-width", 1.0f),
                FillOpacity = GetFloatAttribute(element, "fill-opacity", 1.0f),
                StrokeOpacity = GetFloatAttribute(element, "stroke-opacity", 1.0f),
                Transform = Matrix3x2.Identity // Position and dimensions already transformed
            };
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to parse rectangle element");
            return null;
        }
    }

    private SvgCircle? ParseCircle(XElement element, Matrix3x2 transform)
    {
        try
        {
            var cx = GetFloatAttribute(element, "cx", 0);
            var cy = GetFloatAttribute(element, "cy", 0);
            var r = GetFloatAttribute(element, "r", 0);

            if (r <= 0) return null;

            return new SvgCircle
            {
                Id = GetStringAttribute(element, "id", ""),
                Cx = cx,
                Cy = cy,
                R = r,
                Fill = GetStringAttribute(element, "fill", "black"),
                Stroke = GetStringAttribute(element, "stroke", "none"),
                StrokeWidth = GetFloatAttribute(element, "stroke-width", 1.0f),
                FillOpacity = GetFloatAttribute(element, "fill-opacity", 1.0f),
                StrokeOpacity = GetFloatAttribute(element, "stroke-opacity", 1.0f),
                Transform = transform
            };
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to parse circle element");
            return null;
        }
    }

    private SvgEllipse? ParseEllipse(XElement element, Matrix3x2 transform)
    {
        try
        {
            var cx = GetFloatAttribute(element, "cx", 0);
            var cy = GetFloatAttribute(element, "cy", 0);
            var rx = GetFloatAttribute(element, "rx", 0);
            var ry = GetFloatAttribute(element, "ry", 0);

            if (rx <= 0 || ry <= 0) return null;

            return new SvgEllipse
            {
                Id = GetStringAttribute(element, "id", ""),
                Cx = cx,
                Cy = cy,
                Rx = rx,
                Ry = ry,
                Fill = GetStringAttribute(element, "fill", "black"),
                Stroke = GetStringAttribute(element, "stroke", "none"),
                StrokeWidth = GetFloatAttribute(element, "stroke-width", 1.0f),
                FillOpacity = GetFloatAttribute(element, "fill-opacity", 1.0f),
                StrokeOpacity = GetFloatAttribute(element, "stroke-opacity", 1.0f),
                Transform = transform
            };
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to parse ellipse element");
            return null;
        }
    }

    private SvgPath? ParsePath(XElement element, Matrix3x2 transform)
    {
        try
        {
            var pathData = GetStringAttribute(element, "d", "");
            if (string.IsNullOrEmpty(pathData)) return null;

            return new SvgPath
            {
                Id = GetStringAttribute(element, "id", ""),
                PathData = pathData,
                Fill = GetStringAttribute(element, "fill", "black"),
                Stroke = GetStringAttribute(element, "stroke", "none"),
                StrokeWidth = GetFloatAttribute(element, "stroke-width", 1.0f),
                FillOpacity = GetFloatAttribute(element, "fill-opacity", 1.0f),
                StrokeOpacity = GetFloatAttribute(element, "stroke-opacity", 1.0f),
                Transform = transform
            };
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to parse path element");
            return null;
        }
    }

    private Matrix3x2 GetTransform(XElement element)
    {
        var transformAttr = element.Attribute("transform");
        if (transformAttr == null) return Matrix3x2.Identity;

        try
        {
            var transformValue = transformAttr.Value.Trim();
            
            // Parse translate(x,y)
            if (transformValue.StartsWith("translate("))
            {
                var coords = transformValue.Substring(10, transformValue.Length - 11);
                var parts = coords.Split(',');
                if (parts.Length >= 2 && 
                    float.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var tx) &&
                    float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var ty))
                {
                    return Matrix3x2.CreateTranslation(tx, ty);
                }
            }
            
            // Parse scale(sx,sy) or scale(s)
            if (transformValue.StartsWith("scale("))
            {
                var coords = transformValue.Substring(6, transformValue.Length - 7);
                var parts = coords.Split(',');
                if (parts.Length >= 1 && 
                    float.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var sx))
                {
                    var sy = parts.Length > 1 && float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var syVal) ? syVal : sx;
                    return Matrix3x2.CreateScale(sx, sy);
                }
            }
            
            _logger.LogDebug($"Unsupported transform: {transformValue}");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, $"Failed to parse transform: {transformAttr.Value}");
        }
        
        return Matrix3x2.Identity;
    }

    private async Task ProcessDefsAsync(XElement defsElement, List<SvgElement> elements, Matrix3x2 transform)
    {
        try
        {
            // Process gradient definitions
            foreach (var gradient in defsElement.Elements().Where(e => e.Name.LocalName.StartsWith("radialGradient") || e.Name.LocalName.StartsWith("linearGradient")))
            {
                var gradientId = gradient.Attribute("id")?.Value;
                _logger.LogDebug($"Found gradient definition: {gradient.Name.LocalName} with id: {gradientId}");
                
                if (!string.IsNullOrEmpty(gradientId))
                {
                    // Parse gradient stops
                    var stops = new List<(float offset, string color, float opacity)>();
                    foreach (var stop in gradient.Elements().Where(e => e.Name.LocalName == "stop"))
                    {
                        var offset = GetFloatAttribute(stop, "offset", 0f);
                        var color = stop.Attribute("stop-color")?.Value ?? "#000000";
                        var opacity = GetFloatAttribute(stop, "stop-opacity", 1f);
                        stops.Add((offset, color, opacity));
                    }
                    
                    if (stops.Count >= 2)
                    {
                        // Store gradient information for later use
                        _gradientDefinitions[gradientId] = new GradientInfo
                        {
                            Type = gradient.Name.LocalName.StartsWith("radial") ? "radial" : "linear",
                            Stops = stops
                        };
                        _logger.LogDebug($"Stored gradient {gradientId} with {stops.Count} stops");
                    }
                }
            }
            
            // Process other definitions as needed
            foreach (var child in defsElement.Elements())
            {
                _logger.LogDebug($"Processing defs child: {child.Name.LocalName}");
                // Could process patterns, markers, etc.
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to process defs element");
        }
    }

    private float GetFloatAttribute(XElement element, string name, float defaultValue)
    {
        var attr = element.Attribute(name);
        if (attr == null) return defaultValue;

        // Handle units like "1mm", "2pt", "3px", etc.
        var valueStr = attr.Value.Trim();
        
        // Parse numeric value with units
        if (float.TryParse(valueStr, NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
            return value;
            
        // Try parsing with units removed
        var numericPart = valueStr.TrimEnd('p', 'x', 't', 'm', 'c', 'i', 'n', '%');
        if (float.TryParse(numericPart, NumberStyles.Float, CultureInfo.InvariantCulture, out var numericValue))
        {
            // Convert units to pixels (simplified conversion)
            if (valueStr.EndsWith("mm"))
                return numericValue * 3.779527559f; // 1mm = 3.78px
            else if (valueStr.EndsWith("pt"))
                return numericValue * 1.333333333f; // 1pt = 1.33px
            else if (valueStr.EndsWith("cm"))
                return numericValue * 37.79527559f; // 1cm = 37.8px
            else
                return numericValue;
        }

        return defaultValue;
    }

    private string GetStringAttribute(XElement element, string name, string defaultValue)
    {
        return element.Attribute(name)?.Value ?? defaultValue;
    }

    private SvgLine? ParseLine(XElement element, Matrix3x2 transform)
    {
        try
        {
            var x1 = GetFloatAttribute(element, "x1", 0);
            var y1 = GetFloatAttribute(element, "y1", 0);
            var x2 = GetFloatAttribute(element, "x2", 0);
            var y2 = GetFloatAttribute(element, "y2", 0);

            // Apply transform to line endpoints
            var point1 = Vector2.Transform(new Vector2(x1, y1), transform);
            var point2 = Vector2.Transform(new Vector2(x2, y2), transform);
            
            _logger.LogDebug($"Line: ({x1},{y1}) -> ({point1.X},{point1.Y}), ({x2},{y2}) -> ({point2.X},{point2.Y}), transform: {transform}");

            return new SvgLine
            {
                Id = GetStringAttribute(element, "id", ""),
                X1 = point1.X,
                Y1 = point1.Y,
                X2 = point2.X,
                Y2 = point2.Y,
                Fill = GetStringAttribute(element, "fill", "none"),
                Stroke = GetStringAttribute(element, "stroke", "black"),
                StrokeWidth = GetFloatAttribute(element, "stroke-width", 1.0f),
                FillOpacity = GetFloatAttribute(element, "fill-opacity", 1.0f),
                StrokeOpacity = GetFloatAttribute(element, "stroke-opacity", 1.0f),
                Transform = Matrix3x2.Identity // Points already transformed
            };
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to parse line element");
            return null;
        }
    }

    private SvgPolygon? ParsePolygon(XElement element, Matrix3x2 transform)
    {
        try
        {
            var pointsData = GetStringAttribute(element, "points", "");
            if (string.IsNullOrEmpty(pointsData)) return null;

            var points = ParsePointsData(pointsData);
            if (points.Count < 3) return null; // Need at least 3 points for a polygon

            // Apply transform to all points
            var transformedPoints = points.Select(p => Vector2.Transform(p, transform)).ToList();
            
            _logger.LogDebug($"Polygon: {points.Count} points, transform: {transform}");

            var polygon = new SvgPolygon
            {
                Id = GetStringAttribute(element, "id", ""),
                Points = transformedPoints,
                Fill = GetStringAttribute(element, "fill", "black"),
                Stroke = GetStringAttribute(element, "stroke", "none"),
                StrokeWidth = GetFloatAttribute(element, "stroke-width", 1.0f),
                FillOpacity = GetFloatAttribute(element, "fill-opacity", 1.0f),
                StrokeOpacity = GetFloatAttribute(element, "stroke-opacity", 1.0f),
                Transform = Matrix3x2.Identity // Points already transformed
            };

            // Populate attributes for WMPC data and other attributes
            foreach (var attribute in element.Attributes())
            {
                polygon.Attributes[attribute.Name.LocalName] = attribute.Value;
            }

            return polygon;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to parse polygon element");
            return null;
        }
    }

    private List<Vector2> ParsePointsData(string pointsData)
    {
        var points = new List<Vector2>();
        
        try
        {
            // Split by spaces and commas, handle both "x,y x,y" and "x y x y" formats
            var coords = pointsData.Split(new char[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries);
            
            for (int i = 0; i < coords.Length - 1; i += 2)
            {
                if (float.TryParse(coords[i], NumberStyles.Float, CultureInfo.InvariantCulture, out var x) &&
                    float.TryParse(coords[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out var y))
                {
                    points.Add(new Vector2(x, y));
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, $"Failed to parse points data: {pointsData}");
        }

        return points;
    }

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
                FillOpacity = GetFloatAttribute(element, "fill-opacity", 1.0f),
                StrokeOpacity = GetFloatAttribute(element, "stroke-opacity", 1.0f),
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

    private SvgText? ParseText(XElement element, Matrix3x2 transform)
    {
        try
        {
            var x = GetFloatAttribute(element, "x", 0);
            var y = GetFloatAttribute(element, "y", 0);
            var text = element.Value.Trim();
            
            if (string.IsNullOrEmpty(text)) return null;

            // Parse font size with proper em/px conversion
            var fontSizeStr = GetStringAttribute(element, "font-size", "16px");
            var fontSize = ParseFontSize(fontSizeStr);
            
            // Apply transform to text position
            var textPosition = Vector2.Transform(new Vector2(x, y), transform);
            
            _logger.LogDebug($"Text element: '{text}' at ({x},{y}) -> ({textPosition.X},{textPosition.Y}), fontSize: {fontSize}");

            return new SvgText
            {
                Id = GetStringAttribute(element, "id", ""),
                X = textPosition.X,
                Y = textPosition.Y,
                Text = text,
                FontFamily = GetStringAttribute(element, "font-family", "sans-serif"),
                FontSize = fontSize,
                Fill = GetStringAttribute(element, "fill", "black"),
                Stroke = GetStringAttribute(element, "stroke", "none"),
                StrokeWidth = GetFloatAttribute(element, "stroke-width", 1.0f),
                Transform = Matrix3x2.Identity // Position already transformed
            };
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to parse text element");
            return null;
        }
    }
    
    private float ParseFontSize(string fontSizeStr)
    {
        if (string.IsNullOrEmpty(fontSizeStr)) return 16.0f;
        
        fontSizeStr = fontSizeStr.Trim().ToLower();
        
        // Handle em units (common in SVG)
        if (fontSizeStr.EndsWith("em"))
        {
            var emValue = fontSizeStr.Substring(0, fontSizeStr.Length - 2);
            if (float.TryParse(emValue, NumberStyles.Float, CultureInfo.InvariantCulture, out var em))
            {
                return em * 16.0f; // 1em = 16px (standard)
            }
        }
        
        // Handle px units
        if (fontSizeStr.EndsWith("px"))
        {
            var pxValue = fontSizeStr.Substring(0, fontSizeStr.Length - 2);
            if (float.TryParse(pxValue, NumberStyles.Float, CultureInfo.InvariantCulture, out var px))
            {
                return px;
            }
        }
        
        // Handle pt units
        if (fontSizeStr.EndsWith("pt"))
        {
            var ptValue = fontSizeStr.Substring(0, fontSizeStr.Length - 2);
            if (float.TryParse(ptValue, NumberStyles.Float, CultureInfo.InvariantCulture, out var pt))
            {
                return pt * 1.333f; // 1pt = 1.333px
            }
        }
        
        // Try parsing as plain number
        if (float.TryParse(fontSizeStr, NumberStyles.Float, CultureInfo.InvariantCulture, out var num))
        {
            return num;
        }
        
        return 16.0f; // Default
    }

    private float ParseLength(string lengthValue)
    {
        // Simple length parsing - handles px, pt, etc.
        var numericValue = lengthValue.TrimEnd('p', 'x', 't', 'm', 'c', 'i', 'n', '%');
        if (float.TryParse(numericValue, NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
            return value;
        return 0;
    }
}

public class GradientInfo
{
    public string Type { get; set; } = string.Empty; // "radial" or "linear"
    public List<(float offset, string color, float opacity)> Stops { get; set; } = new();
}