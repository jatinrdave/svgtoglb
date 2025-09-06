using System.Numerics;
using System.Text.RegularExpressions;

namespace SvgToGlbConverter.Api.Models;

/// <summary>
/// Represents an SVG path element with support for path commands
/// </summary>
public class SvgPath : SvgElement
{
    public string PathData { get; set; } = string.Empty;

    /// <summary>
    /// Parse SVG path data and convert to 2D points
    /// </summary>
    /// <param name="resolution">Number of segments for curves</param>
    /// <returns>List of 2D points representing the path</returns>
    public override List<Vector2> ToPoints(int resolution = 10)
    {
        var points = new List<Vector2>();
        var currentPoint = Vector2.Zero;
        var startPoint = Vector2.Zero;

        // Parse path data using regex to extract commands and coordinates
        var pathCommands = ParsePathData(PathData);

        foreach (var command in pathCommands)
        {
            switch (command.Command.ToUpper())
            {
                case "M": // MoveTo
                    currentPoint = new Vector2(command.Values[0], command.Values[1]);
                    startPoint = currentPoint;
                    points.Add(currentPoint);
                    break;

                case "L": // LineTo
                    currentPoint = new Vector2(command.Values[0], command.Values[1]);
                    points.Add(currentPoint);
                    break;

                case "H": // Horizontal line
                    currentPoint = new Vector2(command.Values[0], currentPoint.Y);
                    points.Add(currentPoint);
                    break;

                case "V": // Vertical line
                    currentPoint = new Vector2(currentPoint.X, command.Values[0]);
                    points.Add(currentPoint);
                    break;

                case "C": // Cubic Bezier curve
                    var bezierPoints = GenerateBezierPoints(
                        currentPoint,
                        new Vector2(command.Values[0], command.Values[1]), // Control point 1
                        new Vector2(command.Values[2], command.Values[3]), // Control point 2
                        new Vector2(command.Values[4], command.Values[5]), // End point
                        resolution
                    );
                    points.AddRange(bezierPoints.Skip(1)); // Skip first point as it's currentPoint
                    currentPoint = bezierPoints.Last();
                    break;

                case "Q": // Quadratic Bezier curve
                    var quadBezierPoints = GenerateQuadraticBezierPoints(
                        currentPoint,
                        new Vector2(command.Values[0], command.Values[1]), // Control point
                        new Vector2(command.Values[2], command.Values[3]), // End point
                        resolution
                    );
                    points.AddRange(quadBezierPoints.Skip(1));
                    currentPoint = quadBezierPoints.Last();
                    break;

                case "A": // Arc
                    var arcPoints = GenerateArcPoints(
                        currentPoint,
                        command.Values[0], command.Values[1], // rx, ry
                        command.Values[2], // x-axis-rotation
                        command.Values[3] != 0, command.Values[4] != 0, // large-arc-flag, sweep-flag
                        new Vector2(command.Values[5], command.Values[6]), // end point
                        resolution
                    );
                    points.AddRange(arcPoints.Skip(1));
                    currentPoint = arcPoints.Last();
                    break;

                case "Z": // ClosePath
                    if (Vector2.Distance(currentPoint, startPoint) > 0.001f)
                    {
                        points.Add(startPoint);
                    }
                    currentPoint = startPoint;
                    break;
            }
        }

        return points;
    }

    /// <summary>
    /// Parse SVG path data string into commands and values
    /// </summary>
    private List<PathCommand> ParsePathData(string pathData)
    {
        var commands = new List<PathCommand>();
        var regex = new Regex(@"([MmLlHhVvCcSsQqTtAaZz])\s*([^MmLlHhVvCcSsQqTtAaZz]*)");

        var matches = regex.Matches(pathData);
        foreach (Match match in matches)
        {
            var command = match.Groups[1].Value;
            var valuesString = match.Groups[2].Value;
            var values = ParseNumbers(valuesString);

            commands.Add(new PathCommand { Command = command, Values = values });
        }

        return commands;
    }

    /// <summary>
    /// Parse numbers from a string
    /// </summary>
    private float[] ParseNumbers(string input)
    {
        var numberRegex = new Regex(@"-?\d*\.?\d+(?:[eE][+-]?\d+)?");
        var matches = numberRegex.Matches(input);

        return matches.Cast<Match>()
                     .Select(m => float.Parse(m.Value))
                     .ToArray();
    }

    /// <summary>
    /// Generate points for cubic Bezier curve
    /// </summary>
    private List<Vector2> GenerateBezierPoints(Vector2 start, Vector2 cp1, Vector2 cp2, Vector2 end, int segments)
    {
        var points = new List<Vector2>();

        for (int i = 0; i <= segments; i++)
        {
            float t = (float)i / segments;
            var point = CubicBezier(start, cp1, cp2, end, t);
            points.Add(point);
        }

        return points;
    }

    /// <summary>
    /// Generate points for quadratic Bezier curve
    /// </summary>
    private List<Vector2> GenerateQuadraticBezierPoints(Vector2 start, Vector2 cp, Vector2 end, int segments)
    {
        var points = new List<Vector2>();

        for (int i = 0; i <= segments; i++)
        {
            float t = (float)i / segments;
            var point = QuadraticBezier(start, cp, end, t);
            points.Add(point);
        }

        return points;
    }

    /// <summary>
    /// Generate points for arc
    /// </summary>
    private List<Vector2> GenerateArcPoints(Vector2 start, float rx, float ry, float rotation, 
        bool largeArc, bool sweep, Vector2 end, int segments)
    {
        var points = new List<Vector2>();

        // Simplified arc implementation - would need full elliptical arc math
        // For now, approximate with line segments
        for (int i = 0; i <= segments; i++)
        {
            float t = (float)i / segments;
            var point = Vector2.Lerp(start, end, t);
            points.Add(point);
        }

        return points;
    }

    /// <summary>
    /// Calculate cubic Bezier curve point
    /// </summary>
    private Vector2 CubicBezier(Vector2 start, Vector2 cp1, Vector2 cp2, Vector2 end, float t)
    {
        float u = 1 - t;
        float tt = t * t;
        float uu = u * u;
        float uuu = uu * u;
        float ttt = tt * t;

        Vector2 point = uuu * start;
        point += 3 * uu * t * cp1;
        point += 3 * u * tt * cp2;
        point += ttt * end;

        return point;
    }

    /// <summary>
    /// Calculate quadratic Bezier curve point
    /// </summary>
    private Vector2 QuadraticBezier(Vector2 start, Vector2 cp, Vector2 end, float t)
    {
        float u = 1 - t;
        return u * u * start + 2 * u * t * cp + t * t * end;
    }
}

/// <summary>
/// Represents a path command with its values
/// </summary>
public class PathCommand
{
    public string Command { get; set; } = string.Empty;
    public float[] Values { get; set; } = Array.Empty<float>();
}