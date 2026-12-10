using System;
using System.Collections.Generic;

namespace NN.Data;

/// <summary>A point in pixel coordinates; (0,0) is the top-left corner of the top-left pixel.</summary>
public readonly record struct StrokePoint(double X, double Y);

/// <summary>
/// Draws thick anti-aliased strokes (polylines) into a grayscale grid.
/// </summary>
/// <remarks>
/// For every pixel we take the distance d from its centre to the nearest stroke segment.
/// Ink = clamp(penRadius + 0.5 − d, 0, 1): full ink well inside the pen, a soft
/// one-pixel edge, nothing outside. Overlapping strokes take the maximum, like a real pen.
///
/// The same rasterizer will draw the user's finger strokes in the viewer,
/// so training scribbles and live drawings look alike.
/// </remarks>
public static class StrokeRasterizer
{
    /// <summary>Render strokes into a new width×height ink grid (0..1).</summary>
    public static double[] Render(IEnumerable<IReadOnlyList<StrokePoint>> strokes, int width, int height, double penRadius)
    {
        double[] ink = new double[width * height];
        foreach (IReadOnlyList<StrokePoint> stroke in strokes)
            Draw(stroke, ink, width, height, penRadius);
        return ink;
    }

    /// <summary>Draw one stroke on top of an existing ink grid.</summary>
    public static void Draw(IReadOnlyList<StrokePoint> stroke, Span<double> ink, int width, int height, double penRadius)
    {
        if (stroke.Count == 0) return;

        // A single point is a dot: a zero-length segment.
        int segments = Math.Max(1, stroke.Count - 1);

        for (int s = 0; s < segments; s++)
        {
            StrokePoint a = stroke[s];
            StrokePoint b = stroke[Math.Min(s + 1, stroke.Count - 1)];

            double reach = penRadius + 1.0;
            int xMin = Math.Max(0, (int)Math.Floor(Math.Min(a.X, b.X) - reach));
            int xMax = Math.Min(width - 1, (int)Math.Ceiling(Math.Max(a.X, b.X) + reach));
            int yMin = Math.Max(0, (int)Math.Floor(Math.Min(a.Y, b.Y) - reach));
            int yMax = Math.Min(height - 1, (int)Math.Ceiling(Math.Max(a.Y, b.Y) + reach));

            for (int y = yMin; y <= yMax; y++)
                for (int x = xMin; x <= xMax; x++)
                {
                    double d = DistanceToSegment(x + 0.5, y + 0.5, a, b);
                    double v = Math.Clamp(penRadius + 0.5 - d, 0.0, 1.0);

                    int idx = y * width + x;
                    if (v > ink[idx]) ink[idx] = v;
                }
        }
    }

    /// <summary>Ink 0..1 → bytes 0..255 (MNIST convention).</summary>
    public static byte[] ToBytes(ReadOnlySpan<double> ink)
    {
        byte[] pixels = new byte[ink.Length];
        for (int i = 0; i < ink.Length; i++)
            pixels[i] = (byte)Math.Round(Math.Clamp(ink[i], 0.0, 1.0) * 255.0);
        return pixels;
    }

    private static double DistanceToSegment(double px, double py, StrokePoint a, StrokePoint b)
    {
        double dx = b.X - a.X, dy = b.Y - a.Y;
        double len2 = dx * dx + dy * dy;

        double t = len2 == 0 ? 0 : Math.Clamp(((px - a.X) * dx + (py - a.Y) * dy) / len2, 0.0, 1.0);

        double cx = a.X + t * dx - px;
        double cy = a.Y + t * dy - py;
        return Math.Sqrt(cx * cx + cy * cy);
    }
}
