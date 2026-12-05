using System;
using System.IO;
using System.IO.Compression;

namespace NN.Data;

/// <summary>
/// Reader for the IDX format used by MNIST.
/// </summary>
/// <remarks>
/// Layout (all integers are 32-bit big-endian):
/// <code>
/// images: magic 0x00000803 (2051), count, rows, cols, then count*rows*cols bytes
/// labels: magic 0x00000801 (2049), count, then count bytes
/// </code>
/// Files ending in ".gz" are decompressed on the fly.
/// </remarks>
public static class IdxReader
{
    public const int ImagesMagic = 2051;
    public const int LabelsMagic = 2049;

    public static byte[][] ReadImages(string path, out int rows, out int cols)
    {
        using Stream s = Open(path);
        return ReadImages(s, out rows, out cols);
    }

    public static byte[] ReadLabels(string path)
    {
        using Stream s = Open(path);
        return ReadLabels(s);
    }

    public static byte[][] ReadImages(Stream stream, out int rows, out int cols)
    {
        int magic = ReadInt32BigEndian(stream);
        if (magic != ImagesMagic)
            throw new InvalidDataException($"Not an IDX image file: magic {magic}, expected {ImagesMagic}.");

        int count = ReadInt32BigEndian(stream);
        rows = ReadInt32BigEndian(stream);
        cols = ReadInt32BigEndian(stream);

        byte[][] images = new byte[count][];
        for (int i = 0; i < count; i++)
        {
            images[i] = new byte[rows * cols];
            ReadExactly(stream, images[i]);
        }

        return images;
    }

    public static byte[] ReadLabels(Stream stream)
    {
        int magic = ReadInt32BigEndian(stream);
        if (magic != LabelsMagic)
            throw new InvalidDataException($"Not an IDX label file: magic {magic}, expected {LabelsMagic}.");

        int count = ReadInt32BigEndian(stream);

        byte[] labels = new byte[count];
        ReadExactly(stream, labels);
        return labels;
    }

    private static Stream Open(string path)
    {
        Stream file = File.OpenRead(path);
        return path.EndsWith(".gz", StringComparison.OrdinalIgnoreCase)
            ? new GZipStream(file, CompressionMode.Decompress)
            : file;
    }

    private static int ReadInt32BigEndian(Stream stream)
    {
        Span<byte> b = stackalloc byte[4];
        ReadExactly(stream, b);
        return (b[0] << 24) | (b[1] << 16) | (b[2] << 8) | b[3];
    }

    private static void ReadExactly(Stream stream, Span<byte> buffer)
    {
        try
        {
            stream.ReadExactly(buffer);
        }
        catch (EndOfStreamException)
        {
            throw new InvalidDataException("IDX file is truncated.");
        }
    }
}
