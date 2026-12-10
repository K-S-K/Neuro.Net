using System;
using System.Collections.Generic;
using System.Linq;

namespace NN.Data;

/// <summary>
/// Turns a free-hand drawing (strokes on a square canvas) into a 28×28 image
/// prepared the same way MNIST digits were.
/// </summary>
/// <remarks>
/// Stroke points are in canvas units: (0,0) top-left, (1,1) bottom-right.
///
/// MNIST preparation, repeated here:
/// <list type="number">
/// <item>scale so the longer side of the bounding box is 20 px, keeping the aspect ratio;</item>
/// <item>draw anti-aliased;</item>
/// <item>shift so the centre of mass lands at the centre of the 28×28 image.</item>
/// </list>
///
/// Two deliberate choices:
/// <list type="bullet">
/// <item>The pen is fixed in 28×28 space (<see cref="PenRadius"/>), so a small drawing
/// that gets scaled up does not come out with fat strokes.</item>
/// <item>Upscaling is capped: a drawing smaller than <see cref="MinBoxFraction"/> of the
/// canvas is not blown up to full size. A tiny accidental mark stays tiny —
/// just like the "tiny mark" samples the network learned as "none".</item>
/// </list>
/// </remarks>
public sealed class CanvasNormalizer
{
    public const int Size = DigitClasses.ImageSize; // 28
    public const double TargetBox = 20.0;
    public const double Centre = Size / 2.0;        // 14

    /// <summary>Pen radius in 28×28 pixels. MNIST strokes are about 2–3 px wide.</summary>
    public double PenRadius { get; init; } = 1.2;

    /// <summary>
    /// Drawings whose bounding box is at least this fraction of the canvas
    /// are scaled to the full 20 px; smaller ones are scaled less.
    /// </summary>
    public double MinBoxFraction { get; init; } = 0.25;

    /// <summary>
    /// Normalize like MNIST (<paramref name="raw"/> = false), or just map the whole
    /// canvas onto 28×28 (<paramref name="raw"/> = true) — to see what happens without it.
    /// </summary>
    public byte[] Normalize(IReadOnlyList<IReadOnlyList<StrokePoint>> strokes, bool raw = false)
    {
        List<IReadOnlyList<StrokePoint>> nonEmpty = strokes.Where(s => s.Count > 0).ToList();
        if (nonEmpty.Count == 0)
            return new byte[Size * Size];

        return raw
            ? StrokeRasterizer.ToBytes(Render(nonEmpty, scale: Size, cx: 0.5, cy: 0.5, dx: 0, dy: 0))
            : StrokeRasterizer.ToBytes(NormalizeInk(nonEmpty));
    }

    private double[] NormalizeInk(List<IReadOnlyList<StrokePoint>> strokes)
    {
        // 1) bounding box of all points
        double minX = double.MaxValue, minY = double.MaxValue, maxX = double.MinValue, maxY = double.MinValue;
        foreach (var stroke in strokes)
            foreach (StrokePoint p in stroke)
            {
                minX = Math.Min(minX, p.X); maxX = Math.Max(maxX, p.X);
                minY = Math.Min(minY, p.Y); maxY = Math.Max(maxY, p.Y);
            }

        // 2) scale: longer side → 20 px, but never more than for a MinBoxFraction-sized drawing
        double side = Math.Max(Math.Max(maxX - minX, maxY - minY), MinBoxFraction);
        double scale = TargetBox / side;

        double cx = (minX + maxX) / 2, cy = (minY + maxY) / 2;

        // 3) draw centred by bounding box, measure the centre of mass, draw again shifted
        double[] first = Render(strokes, scale, cx, cy, 0, 0);
        (double mx, double my) = CentreOfMass(first);
        if (double.IsNaN(mx))
            return first;

        return Render(strokes, scale, cx, cy, Centre - mx, Centre - my);
    }

    /// <summary>Map canvas point p to (p − c) · scale + 14 + shift and rasterize.</summary>
    private double[] Render(List<IReadOnlyList<StrokePoint>> strokes, double scale, double cx, double cy, double dx, double dy)
    {
        IEnumerable<IReadOnlyList<StrokePoint>> mapped = strokes.Select(s =>
            (IReadOnlyList<StrokePoint>)s.Select(p => new StrokePoint(
                (p.X - cx) * scale + Centre + dx,
                (p.Y - cy) * scale + Centre + dy)).ToArray());

        return StrokeRasterizer.Render(mapped, Size, Size, PenRadius);
    }

    /// <summary>Ink-weighted mean of pixel centres; NaN when there is no ink.</summary>
    public static (double X, double Y) CentreOfMass(ReadOnlySpan<double> ink)
    {
        double sum = 0, sx = 0, sy = 0;
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                double v = ink[y * Size + x];
                sum += v;
                sx += v * (x + 0.5);
                sy += v * (y + 0.5);
            }

        return sum == 0 ? (double.NaN, double.NaN) : (sx / sum, sy / sum);
    }
}
