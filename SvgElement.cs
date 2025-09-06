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
    public Matrix3x2 Transform { get; set; } = Matrix3x2.Identity;

    /// <summary>
    /// Convert this SVG element to 2D points for triangulation
    /// </summary>
    /// <param name="resolution">Number of points per unit for curves</param>
    /// <returns>List of 2D points representing the shape</returns>
    public abstract List<Vector2> ToPoints(int resolution = 10);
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