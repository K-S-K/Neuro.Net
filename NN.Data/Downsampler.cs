using System;

namespace NN.Data;

/// <summary>
/// Image resizing by area averaging.
/// </summary>
/// <remarks>
/// Every target cell covers a rectangle of the source image — for 28→16 that is
/// 1.75 × 1.75 source pixels. The cell value is the average of the source pixels
/// weighted by how much of each pixel lies inside the rectangle.
/// Unlike "take the nearest pixel", this never drops a thin stroke: its ink is
/// spread over the cells it touches (the total ink is preserved up to the area ratio).
/// </remarks>
public static class Downsampler
{
    public static void Resize(
        ReadOnlySpan<double> src, int srcWidth, int srcHeight,
        Span<double> dst, int dstWidth, int dstHeight)
    {
        if (src.Length < srcWidth * srcHeight)
            throw new ArgumentException("Source buffer is smaller than srcWidth * srcHeight.");
        if (dst.Length < dstWidth * dstHeight)
            throw new ArgumentException("Target buffer is smaller than dstWidth * dstHeight.");

        double sx = (double)srcWidth / dstWidth;   // source pixels per target cell, horizontally
        double sy = (double)srcHeight / dstHeight;
        double cellArea = sx * sy;

        for (int ty = 0; ty < dstHeight; ty++)
        {
            double y0 = ty * sy, y1 = y0 + sy;

            for (int tx = 0; tx < dstWidth; tx++)
            {
                double x0 = tx * sx, x1 = x0 + sx;
                double sum = 0.0;

                for (int py = (int)y0; py < Math.Min(srcHeight, (int)Math.Ceiling(y1)); py++)
                {
                    double oy = Math.Min(y1, py + 1) - Math.Max(y0, py); // vertical overlap 0..1
                    if (oy <= 0) continue;

                    for (int px = (int)x0; px < Math.Min(srcWidth, (int)Math.Ceiling(x1)); px++)
                    {
                        double ox = Math.Min(x1, px + 1) - Math.Max(x0, px);
                        if (ox <= 0) continue;

                        sum += src[py * srcWidth + px] * ox * oy;
                    }
                }

                dst[ty * dstWidth + tx] = sum / cellArea;
            }
        }
    }
}
