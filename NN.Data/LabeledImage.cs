namespace NN.Data;

/// <summary>
/// One 28×28 grayscale image with its class.
/// Pixels are stored row by row (index = y * 28 + x), 0 = no ink, 255 = full ink —
/// the same convention as MNIST.
/// </summary>
public sealed record LabeledImage(byte[] Pixels, int Label);

/// <summary>
/// The 11 output classes: digits 0–9 and "none" (not a digit).
/// </summary>
public static class DigitClasses
{
    public const int ImageSize = 28;

    public const int None = 10;

    public const int Count = 11;

    public static readonly string[] Names =
        { "0", "1", "2", "3", "4", "5", "6", "7", "8", "9", "none" };
}
