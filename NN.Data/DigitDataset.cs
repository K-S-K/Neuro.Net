using System;
using System.Collections.Generic;
using System.IO;

namespace NN.Data;

/// <summary>
/// MNIST file names, download location and checksums.
/// </summary>
public static class MnistFiles
{
    /// <summary>The mirror used by PyTorch torchvision; yann.lecun.com often refuses automated downloads.</summary>
    public const string MirrorUrl = "https://ossci-datasets.s3.amazonaws.com/mnist/";

    public const string TrainImages = "train-images-idx3-ubyte.gz";
    public const string TrainLabels = "train-labels-idx1-ubyte.gz";
    public const string TestImages = "t10k-images-idx3-ubyte.gz";
    public const string TestLabels = "t10k-labels-idx1-ubyte.gz";

    public static readonly string[] All = { TrainImages, TrainLabels, TestImages, TestLabels };

    /// <summary>
    /// SHA-256 of each file, pinned after the first verified download.
    /// A mismatch means the download is corrupted or the mirror changed the file.
    /// (Cross-checked against the MD5 sums published by torchvision.)
    /// </summary>
    public static readonly IReadOnlyDictionary<string, string> Sha256 = new Dictionary<string, string>
    {
        [TrainImages] = "440fcabf73cc546fa21475e81ea370265605f56be210a4024d2ca8f203523609",
        [TrainLabels] = "3552534a0a558bbed6aed32b30c495cca23d567ec52cac8be1a0730e8010255c",
        [TestImages] = "8d422c7b0a1c1c79245a5bcf07fe86e33eeafee792b84584aec276f5a2dbc4e6",
        [TestLabels] = "f7ae60f92e00ec6debd23a6088c31dbd2371eca3ffa0defaefb259924204aec6",
    };
}

/// <summary>
/// Builds the train and test sets: MNIST digits plus generated "none" images.
/// </summary>
public static class DigitDataset
{
    public const int DefaultNoneTrain = 6000;
    public const int DefaultNoneTest = 1000;

    /// <summary>
    /// The test "none" set uses a fixed seed, independent of the training seed,
    /// so test accuracy is comparable between models.
    /// </summary>
    public const int TestNoneSeed = 1_000_003;

    public static List<LabeledImage> LoadTrain(string mnistDir, int noneCount, int seed)
    {
        List<LabeledImage> set = LoadMnist(mnistDir, MnistFiles.TrainImages, MnistFiles.TrainLabels);
        set.AddRange(NoneGenerator.Generate(noneCount, seed));
        return set;
    }

    public static List<LabeledImage> LoadTest(string mnistDir, int noneCount = DefaultNoneTest)
    {
        List<LabeledImage> set = LoadMnist(mnistDir, MnistFiles.TestImages, MnistFiles.TestLabels);
        set.AddRange(NoneGenerator.Generate(noneCount, TestNoneSeed));
        return set;
    }

    public static List<LabeledImage> LoadMnist(string mnistDir, string imagesFile, string labelsFile)
    {
        string imagesPath = Path.Combine(mnistDir, imagesFile);
        string labelsPath = Path.Combine(mnistDir, labelsFile);

        if (!File.Exists(imagesPath) || !File.Exists(labelsPath))
            throw new FileNotFoundException(
                $"MNIST files not found in '{mnistDir}'. Run the trainer's 'download' command first.");

        byte[][] images = IdxReader.ReadImages(imagesPath, out int rows, out int cols);
        byte[] labels = IdxReader.ReadLabels(labelsPath);

        if (rows != DigitClasses.ImageSize || cols != DigitClasses.ImageSize)
            throw new InvalidDataException($"Expected 28×28 images, got {rows}×{cols}.");
        if (images.Length != labels.Length)
            throw new InvalidDataException($"{images.Length} images but {labels.Length} labels.");

        List<LabeledImage> set = new List<LabeledImage>(images.Length);
        for (int i = 0; i < images.Length; i++)
        {
            if (labels[i] > 9)
                throw new InvalidDataException($"Label {labels[i]} at index {i} is not a digit.");
            set.Add(new LabeledImage(images[i], labels[i]));
        }

        return set;
    }
}
