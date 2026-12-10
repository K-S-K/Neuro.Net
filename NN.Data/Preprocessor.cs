using System;

namespace NN.Data;

/// <summary>
/// Turns a 28×28 byte image into the network's input vector:
/// bytes → ink 0..1 → resize to <see cref="Resolution"/> → scale to [ValueMin, ValueMax].
/// </summary>
/// <remarks>
/// The same instance settings must be used for training and for live input,
/// so they are stored in the model file (<c>InputSpec</c>).
///
/// Why ValueMin = 0.01 and not 0: the weight update is Δw = lr · delta · input.
/// An input of exactly 0 never changes the weights that leave it.
/// </remarks>
public sealed class Preprocessor
{
    public const double DefaultValueMin = 0.01;
    public const double DefaultValueMax = 1.0;

    private readonly double[] ink28 = new double[DigitClasses.ImageSize * DigitClasses.ImageSize];

    public int Resolution { get; }
    public double ValueMin { get; }
    public double ValueMax { get; }

    /// <summary>Length of the produced input vector.</summary>
    public int InputSize => Resolution * Resolution;

    public Preprocessor(int resolution, double valueMin = DefaultValueMin, double valueMax = DefaultValueMax)
    {
        if (resolution < 1 || resolution > DigitClasses.ImageSize)
            throw new ArgumentOutOfRangeException(nameof(resolution), resolution, $"Must be 1..{DigitClasses.ImageSize}.");

        Resolution = resolution;
        ValueMin = valueMin;
        ValueMax = valueMax;
    }

    /// <summary>
    /// Write the input vector for <paramref name="pixels28"/> into <paramref name="input"/>.
    /// Not thread-safe: uses an internal buffer.
    /// </summary>
    public void Apply(ReadOnlySpan<byte> pixels28, Span<double> input)
    {
        int n = DigitClasses.ImageSize;

        if (pixels28.Length != n * n)
            throw new ArgumentException($"Expected {n * n} pixels, got {pixels28.Length}.");
        if (input.Length < InputSize)
            throw new ArgumentException($"Input buffer too small: need {InputSize}, got {input.Length}.");

        for (int i = 0; i < ink28.Length; i++)
            ink28[i] = pixels28[i] / 255.0;

        if (Resolution == n)
            ink28.AsSpan().CopyTo(input);
        else
            Downsampler.Resize(ink28, n, n, input, Resolution, Resolution);

        double range = ValueMax - ValueMin;
        for (int i = 0; i < InputSize; i++)
            input[i] = ValueMin + input[i] * range;
    }
}
