using System.Numerics;

namespace SvgToGlbConverter.Api.Models;

/// <summary>
/// Represents a basic SVG element with common properties
/// </summary>
public abstract class SvgElement
{
    public string Id { get; set; } = string.Empty;
    public string Fill { get; set; } = "black";
    public string Stroke { get; set; } = "none";
    public float StrokeWidth { get; set; } = 1.0f;
    public float FillOpacity { get; set; } = 1.0f;
    public float StrokeOpacity { get; set; } = 1.0f;
    public Matrix3x2 Transform { get; set; } = Matrix3x2.Identity;
    
    // Additional attributes storage for WMPC data and other attributes
    public Dictionary<string, string> Attributes { get; set; } = new();

    /// <summary>
    /// Get an attribute value by name
    /// </summary>
    public string GetAttribute(string name)
    {
        return Attributes.TryGetValue(name, out var value) ? value : string.Empty;
    }

    /// <summary>
    /// Convert this SVG element to 2D points for triangulation
    /// </summary>
    /// <param name="resolution">Number of points per unit for curves</param>
    /// <returns>List of 2D points representing the shape</returns>
    public abstract List<Vector2> ToPoints(int resolution = 10);
    
    /// <summary>
    /// Convert this SVG element to 2D points for stroke/outline triangulation
    /// </summary>
    /// <param name="resolution">Number of points per unit for curves</param>
    /// <returns>List of 2D points representing the stroke outline</returns>
    public virtual List<Vector2> ToStrokePoints(int resolution = 10)
    {
        // Default implementation: return the same points as ToPoints
        // Subclasses can override to provide stroke-specific geometry
        return ToPoints(resolution);
    }
}

/// <summary>
/// Represents an SVG rectangle element
/// </summary>
public class SvgRectangle : SvgElement
{
    public float X { get; set; }
    public float Y { get; set; }
    public float Width { get; set; }
    public float Height { get; set; }
    public float Rx { get; set; } // Rounded corner radius X
    public float Ry { get; set; } // Rounded corner radius Y

    public override List<Vector2> ToPoints(int resolution = 10)
    {
        var points = new List<Vector2>();

        if (Rx > 0 || Ry > 0)
        {
            // Rounded rectangle - generate points along the rounded edges
            var rx = Math.Min(Rx, Width / 2);
            var ry = Math.Min(Ry, Height / 2);

            // Top edge with right corner
            for (int i = 0; i <= resolution; i++)
            {
                var t = (float)i / resolution;
                if (i < resolution * 0.8f) // Straight part
                {
                    points.Add(new Vector2(X + rx + t * (Width - 2 * rx), Y));
                }
                else // Curved part
                {
                    var angle = (t - 0.8f) * 5 * (float)(Math.PI / 2);
                    points.Add(new Vector2(X + Width - rx + rx * (float)Math.Cos(angle), 
                                         Y + ry - ry * (float)Math.Sin(angle)));
                }
            }

            // Continue for other edges...
            // Right edge, bottom edge with corners, left edge with corners
            // For brevity, showing simplified version
        }
        else
        {
            // Simple rectangle
            points.Add(new Vector2(X, Y));
            points.Add(new Vector2(X + Width, Y));
            points.Add(new Vector2(X + Width, Y + Height));
            points.Add(new Vector2(X, Y + Height));
        }

        return points;
    }

    public override List<Vector2> ToStrokePoints(int resolution = 10)
    {
        // For stroke, use the same points as fill but they will be extruded with minimal depth
        // This creates thin stroke appearance without complex geometry
        return ToPoints(resolution);
    }
}

/// <summary>
/// Represents an SVG circle element
/// </summary>
public class SvgCircle : SvgElement
{
    public float Cx { get; set; } // Center X
    public float Cy { get; set; } // Center Y
    public float R { get; set; }  // Radius

    public override List<Vector2> ToPoints(int resolution = 32)
    {
        var points = new List<Vector2>();

        for (int i = 0; i < resolution; i++)
        {
            var angle = 2 * Math.PI * i / resolution;
            var x = Cx + R * (float)Math.Cos(angle);
            var y = Cy + R * (float)Math.Sin(angle);
            points.Add(new Vector2(x, y));
        }

        return points;
    }
}

/// <summary>
/// Represents an SVG ellipse element
/// </summary>
public class SvgEllipse : SvgElement
{
    public float Cx { get; set; } // Center X
    public float Cy { get; set; } // Center Y
    public float Rx { get; set; } // X radius
    public float Ry { get; set; } // Y radius

    public override List<Vector2> ToPoints(int resolution = 32)
    {
        var points = new List<Vector2>();

        for (int i = 0; i < resolution; i++)
        {
            var angle = 2 * Math.PI * i / resolution;
            var x = Cx + Rx * (float)Math.Cos(angle);
            var y = Cy + Ry * (float)Math.Sin(angle);
            points.Add(new Vector2(x, y));
        }

        return points;
    }
}

/// <summary>
/// Represents an SVG line element
/// </summary>
public class SvgLine : SvgElement
{
    public float X1 { get; set; } // Start X
    public float Y1 { get; set; } // Start Y
    public float X2 { get; set; } // End X
    public float Y2 { get; set; } // End Y

    public override List<Vector2> ToPoints(int resolution = 2)
    {
        // For 3D extrusion, convert line to a rectangle with proper thickness
        var points = new List<Vector2>();
        
        // Calculate line direction and perpendicular
        var dx = X2 - X1;
        var dy = Y2 - Y1;
        var length = MathF.Sqrt(dx * dx + dy * dy);
        
        if (length > 0)
        {
            // Normalize direction
            dx /= length;
            dy /= length;
            
            // Calculate perpendicular (for line thickness)
            var perpX = -dy;
            var perpY = dx;
            
            // Use actual stroke width, with very small minimum thickness for thin lines
            var halfThickness = Math.Max(StrokeWidth / 2.0f, 0.5f);
            
            // Create rectangle around the line
            points.Add(new Vector2(X1 + perpX * halfThickness, Y1 + perpY * halfThickness));
            points.Add(new Vector2(X2 + perpX * halfThickness, Y2 + perpY * halfThickness));
            points.Add(new Vector2(X2 - perpX * halfThickness, Y2 - perpY * halfThickness));
            points.Add(new Vector2(X1 - perpX * halfThickness, Y1 - perpY * halfThickness));
        }
        else
        {
            // Degenerate line - create a small square
            var halfThickness = Math.Max(StrokeWidth / 2.0f, 0.5f);
            points.Add(new Vector2(X1 - halfThickness, Y1 - halfThickness));
            points.Add(new Vector2(X1 + halfThickness, Y1 - halfThickness));
            points.Add(new Vector2(X1 + halfThickness, Y1 + halfThickness));
            points.Add(new Vector2(X1 - halfThickness, Y1 + halfThickness));
        }
        
        return points;
    }
}

/// <summary>
/// Represents an SVG polygon element
/// </summary>
public class SvgPolygon : SvgElement
{
    public List<Vector2> Points { get; set; } = new List<Vector2>();

    public override List<Vector2> ToPoints(int resolution = 10)
    {
        return new List<Vector2>(Points);
    }

    public override List<Vector2> ToStrokePoints(int resolution = 10)
    {
        // For stroke, use the same points as fill but they will be extruded with minimal depth
        // This creates thin stroke appearance without complex geometry
        return new List<Vector2>(Points);
    }
}

/// <summary>
/// Represents an SVG polyline element
/// </summary>
public class SvgPolyline : SvgElement
{
    public List<Vector2> Points { get; set; } = new List<Vector2>();

    public override List<Vector2> ToPoints(int resolution = 2)
    {
        // For 3D extrusion, polyline needs to be closed to create a solid
        var points = new List<Vector2>(Points);
        
        // Close the polyline if it's not already closed
        if (points.Count > 2 && points[0] != points[points.Count - 1])
        {
            points.Add(points[0]);
        }
        
        return points;
    }
}

/// <summary>
/// Represents an SVG text element
/// </summary>
public class SvgText : SvgElement
{
    public float X { get; set; }
    public float Y { get; set; }
    public string Text { get; set; } = string.Empty;
    public string FontFamily { get; set; } = "sans-serif";
    public float FontSize { get; set; } = 16.0f;

    public override List<Vector2> ToPoints(int resolution = 10)
    {
        // Create improved text geometry using character-specific shapes
        var points = new List<Vector2>();
        var charWidth = FontSize * 0.6f;
        var charHeight = FontSize;
        var currentX = X;
        
        // Ensure text is visible by making it larger if too small
        if (charHeight < 16.0f)
        {
            charHeight = 16.0f;
            charWidth = charHeight * 0.6f;
        }
        
        // Make text even larger for better visibility
        charHeight *= 2.0f;
        charWidth *= 2.0f;
        
        foreach (char c in Text)
        {
            // Create character-specific geometry
            var charPoints = GetCharacterPoints(c, currentX, Y, charWidth, charHeight);
            points.AddRange(charPoints);
            currentX += charWidth;
        }
        
        return points;
    }
    
    private List<Vector2> GetCharacterPoints(char c, float x, float y, float width, float height)
    {
        // Create simplified character shapes using multiple rectangles
        // This is a basic approximation - a production system would use actual font outlines
        return c switch
        {
            'v' => CreateVShape(x, y, width, height),
            'T' => CreateTShape(x, y, width, height),
            '^' => CreateArrowShape(x, y, width, height),
            '1' => CreateOneShape(x, y, width, height),
            '0' => CreateZeroShape(x, y, width, height),
            '4' => CreateFourShape(x, y, width, height),
            '8' => CreateEightShape(x, y, width, height),
            '5' => CreateFiveShape(x, y, width, height),
            '7' => CreateSevenShape(x, y, width, height),
            '2' => CreateTwoShape(x, y, width, height),
            'V' => CreateVShape(x, y, width, height),
            'i' => CreateIShape(x, y, width, height),
            'e' => CreateEShape(x, y, width, height),
            'w' => CreateWShape(x, y, width, height),
            'd' => CreateDShape(x, y, width, height),
            'f' => CreateFShape(x, y, width, height),
            'r' => CreateRShape(x, y, width, height),
            'o' => CreateOShape(x, y, width, height),
            'm' => CreateMShape(x, y, width, height),
            's' => CreateSShape(x, y, width, height),
            _ => CreateDefaultShape(x, y, width, height) // Default rectangle for unknown characters
        };
    }
    
    private List<Vector2> CreateVShape(float x, float y, float width, float height)
    {
        var points = new List<Vector2>();
        var resolution = 12; // Higher resolution for smoother curves
        
        // Left side of V
        for (int i = 0; i <= resolution; i++)
        {
            float t = (float)i / resolution;
            float px = x + width * 0.3f * t;
            float py = y + height * (1 - t * 0.7f);
            points.Add(new Vector2(px, py));
        }
        
        // Right side of V
        for (int i = 0; i <= resolution; i++)
        {
            float t = (float)i / resolution;
            float px = x + width * 0.7f + width * 0.3f * t;
            float py = y + height * (1 - (1 - t) * 0.7f);
            points.Add(new Vector2(px, py));
        }
        
        return points;
    }
    
    private List<Vector2> CreateTShape(float x, float y, float width, float height)
    {
        var points = new List<Vector2>();
        var resolution = 8;
        
        // Top horizontal bar
        for (int i = 0; i <= resolution; i++)
        {
            float t = (float)i / resolution;
            points.Add(new Vector2(x + width * t, y));
        }
        
        // Vertical stem
        for (int i = 0; i <= resolution; i++)
        {
            float t = (float)i / resolution;
            points.Add(new Vector2(x + width * 0.5f, y + height * t));
        }
        
        return points;
    }
    
    private List<Vector2> CreateArrowShape(float x, float y, float width, float height)
    {
        var points = new List<Vector2>();
        var resolution = 10;
        
        // Create smooth upward-pointing arrow
        for (int i = 0; i <= resolution; i++)
        {
            float t = (float)i / resolution;
            float px = x + width * 0.5f + (width * 0.5f) * (float)Math.Cos(Math.PI * t);
            float py = y + height * t;
            points.Add(new Vector2(px, py));
        }
        
        return points;
    }
    
    private List<Vector2> CreateOneShape(float x, float y, float width, float height)
    {
        return new List<Vector2>
        {
            new Vector2(x + width * 0.4f, y),
            new Vector2(x + width * 0.6f, y),
            new Vector2(x + width * 0.6f, y + height),
            new Vector2(x + width * 0.4f, y + height)
        };
    }
    
    private List<Vector2> CreateZeroShape(float x, float y, float width, float height)
    {
        return new List<Vector2>
        {
            new Vector2(x + width * 0.2f, y),
            new Vector2(x + width * 0.8f, y),
            new Vector2(x + width * 0.8f, y + height),
            new Vector2(x + width * 0.2f, y + height)
        };
    }
    
    private List<Vector2> CreateFourShape(float x, float y, float width, float height)
    {
        return new List<Vector2>
        {
            new Vector2(x, y + height * 0.6f),
            new Vector2(x + width * 0.6f, y + height * 0.6f),
            new Vector2(x + width * 0.6f, y),
            new Vector2(x + width * 0.8f, y),
            new Vector2(x + width * 0.8f, y + height),
            new Vector2(x + width * 0.6f, y + height)
        };
    }
    
    private List<Vector2> CreateEightShape(float x, float y, float width, float height)
    {
        return new List<Vector2>
        {
            new Vector2(x + width * 0.2f, y),
            new Vector2(x + width * 0.8f, y),
            new Vector2(x + width * 0.8f, y + height * 0.5f),
            new Vector2(x + width * 0.2f, y + height * 0.5f),
            new Vector2(x + width * 0.2f, y + height),
            new Vector2(x + width * 0.8f, y + height)
        };
    }
    
    private List<Vector2> CreateFiveShape(float x, float y, float width, float height)
    {
        return new List<Vector2>
        {
            new Vector2(x, y),
            new Vector2(x + width * 0.8f, y),
            new Vector2(x + width * 0.8f, y + height * 0.4f),
            new Vector2(x + width * 0.2f, y + height * 0.4f),
            new Vector2(x + width * 0.2f, y + height),
            new Vector2(x + width, y + height)
        };
    }
    
    private List<Vector2> CreateSevenShape(float x, float y, float width, float height)
    {
        return new List<Vector2>
        {
            new Vector2(x, y),
            new Vector2(x + width, y),
            new Vector2(x + width * 0.3f, y + height),
            new Vector2(x + width * 0.1f, y + height)
        };
    }
    
    private List<Vector2> CreateTwoShape(float x, float y, float width, float height)
    {
        return new List<Vector2>
        {
            new Vector2(x, y),
            new Vector2(x + width, y),
            new Vector2(x + width, y + height * 0.4f),
            new Vector2(x, y + height * 0.4f),
            new Vector2(x, y + height),
            new Vector2(x + width, y + height)
        };
    }
    
    private List<Vector2> CreateIShape(float x, float y, float width, float height)
    {
        return new List<Vector2>
        {
            new Vector2(x + width * 0.4f, y),
            new Vector2(x + width * 0.6f, y),
            new Vector2(x + width * 0.6f, y + height),
            new Vector2(x + width * 0.4f, y + height)
        };
    }
    
    private List<Vector2> CreateEShape(float x, float y, float width, float height)
    {
        return new List<Vector2>
        {
            new Vector2(x, y),
            new Vector2(x + width * 0.8f, y),
            new Vector2(x + width * 0.8f, y + height * 0.2f),
            new Vector2(x + width * 0.3f, y + height * 0.2f),
            new Vector2(x + width * 0.3f, y + height * 0.4f),
            new Vector2(x + width * 0.6f, y + height * 0.4f),
            new Vector2(x + width * 0.6f, y + height * 0.6f),
            new Vector2(x + width * 0.3f, y + height * 0.6f),
            new Vector2(x + width * 0.3f, y + height * 0.8f),
            new Vector2(x + width * 0.8f, y + height * 0.8f),
            new Vector2(x + width * 0.8f, y + height),
            new Vector2(x, y + height)
        };
    }
    
    private List<Vector2> CreateWShape(float x, float y, float width, float height)
    {
        return new List<Vector2>
        {
            new Vector2(x, y + height),
            new Vector2(x + width * 0.25f, y),
            new Vector2(x + width * 0.5f, y + height * 0.5f),
            new Vector2(x + width * 0.75f, y),
            new Vector2(x + width, y + height)
        };
    }
    
    private List<Vector2> CreateDShape(float x, float y, float width, float height)
    {
        return new List<Vector2>
        {
            new Vector2(x, y),
            new Vector2(x + width * 0.6f, y),
            new Vector2(x + width, y + height * 0.3f),
            new Vector2(x + width, y + height * 0.7f),
            new Vector2(x + width * 0.6f, y + height),
            new Vector2(x, y + height)
        };
    }
    
    private List<Vector2> CreateFShape(float x, float y, float width, float height)
    {
        return new List<Vector2>
        {
            new Vector2(x, y),
            new Vector2(x + width * 0.8f, y),
            new Vector2(x + width * 0.8f, y + height * 0.2f),
            new Vector2(x + width * 0.3f, y + height * 0.2f),
            new Vector2(x + width * 0.3f, y + height * 0.4f),
            new Vector2(x + width * 0.6f, y + height * 0.4f),
            new Vector2(x + width * 0.6f, y + height * 0.6f),
            new Vector2(x + width * 0.3f, y + height * 0.6f),
            new Vector2(x + width * 0.3f, y + height),
            new Vector2(x, y + height)
        };
    }
    
    private List<Vector2> CreateRShape(float x, float y, float width, float height)
    {
        return new List<Vector2>
        {
            new Vector2(x, y),
            new Vector2(x + width * 0.6f, y),
            new Vector2(x + width, y + height * 0.3f),
            new Vector2(x + width, y + height * 0.5f),
            new Vector2(x + width * 0.6f, y + height * 0.5f),
            new Vector2(x + width * 0.3f, y + height * 0.5f),
            new Vector2(x + width * 0.3f, y + height),
            new Vector2(x, y + height)
        };
    }
    
    private List<Vector2> CreateOShape(float x, float y, float width, float height)
    {
        return new List<Vector2>
        {
            new Vector2(x + width * 0.2f, y),
            new Vector2(x + width * 0.8f, y),
            new Vector2(x + width * 0.8f, y + height),
            new Vector2(x + width * 0.2f, y + height)
        };
    }
    
    private List<Vector2> CreateMShape(float x, float y, float width, float height)
    {
        return new List<Vector2>
        {
            new Vector2(x, y + height),
            new Vector2(x + width * 0.2f, y),
            new Vector2(x + width * 0.5f, y + height * 0.5f),
            new Vector2(x + width * 0.8f, y),
            new Vector2(x + width, y + height)
        };
    }
    
    private List<Vector2> CreateSShape(float x, float y, float width, float height)
    {
        return new List<Vector2>
        {
            new Vector2(x + width * 0.2f, y),
            new Vector2(x + width * 0.8f, y),
            new Vector2(x + width * 0.8f, y + height * 0.4f),
            new Vector2(x + width * 0.2f, y + height * 0.4f),
            new Vector2(x + width * 0.2f, y + height),
            new Vector2(x + width * 0.8f, y + height)
        };
    }
    
    private List<Vector2> CreateDefaultShape(float x, float y, float width, float height)
    {
        // Default rectangle for unknown characters
        return new List<Vector2>
        {
            new Vector2(x, y),
            new Vector2(x + width, y),
            new Vector2(x + width, y + height),
            new Vector2(x, y + height)
        };
    }
}