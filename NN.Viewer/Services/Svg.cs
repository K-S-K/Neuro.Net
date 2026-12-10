using System.Globalization;

namespace NN.Viewer.Services;

/// <summary>Helpers for writing SVG attributes and colours.</summary>
public static class Svg
{
    /// <summary>Number for an SVG attribute: always a dot as decimal separator, whatever the browser culture.</summary>
    public static string F(double v) => v.ToString("0.##", CultureInfo.InvariantCulture);

    public const string Positive = "rgb(10,125,85)";     // green: pushes the target up
    public const string Negative = "rgb(214,51,132)";    // pink: pushes the target down

    /// <summary>Greyscale for an activation in 0..1: white = 0, black = 1.</summary>
    public static string Grey(double activation)
    {
        int g = (int)Math.Round(255 * (1 - Math.Clamp(activation, 0, 1)));
        return $"rgb({g},{g},{g})";
    }

    /// <summary>Diverging colour for t in −1..1: pink ← white → green.</summary>
    public static string Diverging(double t)
    {
        t = Math.Clamp(t, -1, 1);
        (int r, int g, int b) = t >= 0 ? (10, 125, 85) : (214, 51, 132);
        double a = Math.Abs(t);
        return $"rgb({Mix(r, a)},{Mix(g, a)},{Mix(b, a)})";
    }

    private static int Mix(int c, double a) => (int)Math.Round(255 + (c - 255) * a);
}
