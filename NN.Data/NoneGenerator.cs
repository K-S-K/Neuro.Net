using System;
using System.Collections.Generic;

namespace NN.Data;

/// <summary>
/// Generates 28×28 "not a digit" images for class <see cref="DigitClasses.None"/>.
/// </summary>
/// <remarks>
/// Mix: 20% blank or a tiny mark, 20% pixel noise, 60% scribbles.
///
/// Scribbles always have 3–6 strokes. One or two random strokes too often look like
/// a real digit (a straight line is a "1", a loop is a "0"); labelling those "none"
/// would teach the network a contradiction (label noise).
///
/// Deterministic: the same seed always gives the same images.
/// </remarks>
public static class NoneGenerator
{
    public const double BlankShare = 0.2;
    public const double NoiseShare = 0.2;

    public const int MinScribbleStrokes = 3;
    public const int MaxScribbleStrokes = 6;

    public enum Kind { Blank, Noise, Scribble }

    public static List<LabeledImage> Generate(int count, int seed)
    {
        Random rnd = new Random(seed);

        int blank = (int)Math.Round(count * BlankShare);
        int noise = (int)Math.Round(count * NoiseShare);

        List<LabeledImage> result = new List<LabeledImage>(count);
        for (int i = 0; i < count; i++)
        {
            Kind kind = i < blank ? Kind.Blank : i < blank + noise ? Kind.Noise : Kind.Scribble;
            result.Add(new LabeledImage(GenerateOne(kind, rnd, out _), DigitClasses.None));
        }

        return result;
    }

    /// <summary>
    /// One image of the given kind. <paramref name="strokeCount"/> reports how many
    /// strokes were drawn (0 for noise and empty images) — used by tests.
    /// </summary>
    public static byte[] GenerateOne(Kind kind, Random rnd, out int strokeCount)
    {
        const int n = DigitClasses.ImageSize;
        double[] ink;

        switch (kind)
        {
            case Kind.Blank:
                if (rnd.NextDouble() < 0.5)
                {
                    strokeCount = 0;
                    ink = new double[n * n];
                }
                else
                {
                    // a dot or a short tick (≤ 3 px) somewhere on the canvas
                    strokeCount = 1;
                    double x = 4 + rnd.NextDouble() * 20, y = 4 + rnd.NextDouble() * 20;
                    double len = rnd.NextDouble() * 3, angle = rnd.NextDouble() * Math.PI * 2;
                    StrokePoint[] tick =
                    {
                        new(x, y),
                        new(x + len * Math.Cos(angle), y + len * Math.Sin(angle)),
                    };
                    ink = StrokeRasterizer.Render([tick], n, n, PenRadius(rnd));
                }
                break;

            case Kind.Noise:
                strokeCount = 0;
                ink = new double[n * n];
                double density = 0.03 + rnd.NextDouble() * 0.37;
                for (int i = 0; i < ink.Length; i++)
                    if (rnd.NextDouble() < density)
                        ink[i] = 0.25 + rnd.NextDouble() * 0.75;
                break;

            default:
                strokeCount = rnd.Next(MinScribbleStrokes, MaxScribbleStrokes + 1);
                double pen = PenRadius(rnd);
                List<IReadOnlyList<StrokePoint>> strokes = new();
                for (int s = 0; s < strokeCount; s++)
                    strokes.Add(RandomStroke(rnd));
                ink = StrokeRasterizer.Render(strokes, n, n, pen);
                break;
        }

        return ToBytes(ink);
    }

    /// <summary>
    /// Pen radius similar to MNIST strokes (about 2–3 px wide at 28×28).
    /// </summary>
    private static double PenRadius(Random rnd) => 0.9 + rnd.NextDouble() * 0.6;

    /// <summary>
    /// A wandering curve: start somewhere in the digit area, step 1.5 px,
    /// turn a little at every step. Kept inside the 20×20 area MNIST digits use.
    /// </summary>
    private static List<StrokePoint> RandomStroke(Random rnd)
    {
        const double lo = 4, hi = 24, step = 1.5;

        double x = 6 + rnd.NextDouble() * 16;
        double y = 6 + rnd.NextDouble() * 16;
        double heading = rnd.NextDouble() * Math.PI * 2;
        double turnRate = 0.2 + rnd.NextDouble() * 0.6;
        int steps = rnd.Next(6, 17);

        List<StrokePoint> points = new() { new(x, y) };
        for (int i = 0; i < steps; i++)
        {
            heading += (rnd.NextDouble() * 2 - 1) * turnRate;
            x = Math.Clamp(x + step * Math.Cos(heading), lo, hi);
            y = Math.Clamp(y + step * Math.Sin(heading), lo, hi);
            points.Add(new(x, y));
        }

        return points;
    }

    private static byte[] ToBytes(double[] ink)
    {
        byte[] pixels = new byte[ink.Length];
        for (int i = 0; i < ink.Length; i++)
            pixels[i] = (byte)Math.Round(Math.Clamp(ink[i], 0.0, 1.0) * 255.0);
        return pixels;
    }
}
