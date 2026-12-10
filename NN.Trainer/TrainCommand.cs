using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;

using NN.Data;
using NN.Model;
using NN.Solver;

namespace NN.Trainer;

/// <summary>
/// <c>train</c> — train a network on MNIST + generated "none" images, report, save.
/// </summary>
public static class TrainCommand
{
    /// <summary>
    /// Targets 0.01 / 0.99 instead of 0 / 1: a sigmoid reaches 0 or 1 only at infinity,
    /// so exact targets would push weights to grow forever (and saturate).
    /// </summary>
    public const double TargetLow = 0.01;
    public const double TargetHigh = 0.99;

    public static int Run(CommandLine cl)
    {
        int res = cl.GetInt("res", 16);
        int[] hidden = cl.GetIntList("layers", new[] { 20, 20 });
        int epochs = cl.GetInt("epochs", 5);
        double lr = cl.GetDouble("lr", 0.1);
        int seed = cl.GetInt("seed", 42);
        WeightInit init = cl.GetEnum("init", WeightInit.ScaledNormal);
        int noneTrain = cl.GetInt("none-train", DigitDataset.DefaultNoneTrain);
        int noneTest = cl.GetInt("none-test", DigitDataset.DefaultNoneTest);
        string dataDir = cl.GetString("data", Program.DefaultDataDir);

        int[] topology = new[] { res * res }.Concat(hidden).Append(DigitClasses.Count).ToArray();
        string name = $"mnist{res}-{string.Join("-", topology.Skip(1))}";
        string outPath = cl.GetString("out", Path.Combine(Program.DefaultModelsDir, name + ".model.json"));
        cl.EnsureAllUsed();

        if (epochs < 1) throw new UsageException("--epochs must be at least 1.");
        if (hidden.Any(h => h < 1)) throw new UsageException("--layers sizes must be positive.");

        // ---- data ----
        Stopwatch sw = Stopwatch.StartNew();
        List<LabeledImage> train = DigitDataset.LoadTrain(dataDir, noneTrain, seed);
        List<LabeledImage> test = DigitDataset.LoadTest(dataDir, noneTest);
        Console.WriteLine($"Data: {train.Count} train, {test.Count} test samples ({sw.Elapsed.TotalSeconds:F1}s)");

        Preprocessor pre = new Preprocessor(res);

        double[][] targets = Enumerable.Range(0, DigitClasses.Count)
            .Select(c => Enumerable.Range(0, DigitClasses.Count).Select(i => i == c ? TargetHigh : TargetLow).ToArray())
            .ToArray();

        // ---- network ----
        NeuroNetwork network = new NeuroNetwork(topology);
        network.Seed(seed, init);
        ILayerView outputLayer = network.Layers[network.Layers.Count - 1];

        Console.WriteLine($"Network: {string.Join("-", topology)}, init {init}, lr {lr}, seed {seed}, {epochs} epoch(s)");

        TrainingLog log = new TrainingLog
        {
            Model = Path.GetFileName(outPath),
            Topology = topology,
            Resolution = res,
            LearningRate = lr,
            Seed = seed,
            WeightInit = init.ToString(),
            TrainSamples = train.Count,
            TestSamples = test.Count,
            StartedUtc = DateTime.UtcNow,
        };

        // ---- training ----
        Random shuffleRnd = new Random(seed);
        int[] order = Enumerable.Range(0, train.Count).ToArray();
        double[] input = new double[pre.InputSize];
        double[] output = new double[DigitClasses.Count];
        bool interactive = !Console.IsOutputRedirected;

        Stopwatch total = Stopwatch.StartNew();
        ConfusionMatrix cm = null;

        for (int epoch = 1; epoch <= epochs; epoch++)
        {
            // Shuffle every epoch: in label order the network would keep forgetting earlier digits.
            shuffleRnd.Shuffle(order);

            Stopwatch ep = Stopwatch.StartNew();
            double lossSum = 0;

            for (int k = 0; k < order.Length; k++)
            {
                LabeledImage sample = train[order[k]];
                double[] target = targets[sample.Label];

                pre.Apply(sample.Pixels, input);
                network.Train(input, target, lr);

                // outputs still hold the forward pass made before this update
                outputLayer.CopyActivationsTo(output);
                double se = 0;
                for (int i = 0; i < output.Length; i++)
                    se += (target[i] - output[i]) * (target[i] - output[i]);
                lossSum += se / output.Length;

                if (interactive && (k + 1) % 2000 == 0)
                    Console.Write($"\rEpoch {epoch}/{epochs}  {Bar(k + 1, order.Length)}  {k + 1}/{order.Length}  " +
                                  $"loss {lossSum / (k + 1):F4}  {(k + 1) / ep.Elapsed.TotalSeconds:N0} samples/s   ");
            }

            double trainSec = ep.Elapsed.TotalSeconds;
            cm = Evaluation.Evaluate(network, test, pre);

            var entry = new TrainingLog.EpochEntry
            {
                Epoch = epoch,
                TrainLoss = lossSum / order.Length,
                TestAccuracy = cm.Accuracy,
                ClassAccuracy = Enumerable.Range(0, cm.ClassCount).Select(cm.ClassAccuracy).ToArray(),
                DurationSec = trainSec,
                SamplesPerSec = order.Length / trainSec,
            };
            log.Epochs.Add(entry);

            if (interactive) Console.Write("\r" + new string(' ', 110) + "\r");
            Console.WriteLine($"Epoch {epoch}/{epochs}  done in {trainSec:F1}s ({entry.SamplesPerSec:N0} samples/s)  " +
                              $"train loss {entry.TrainLoss:F4}  test accuracy {cm.Accuracy.Pct()}");
        }

        Console.WriteLine();
        Console.Write(cm.Format(DigitClasses.Names));

        // ---- save ----
        NetworkModel model = network.ToModel();
        model.Name = name;
        model.Input = new InputSpec { Width = res, Height = res, ValueMin = pre.ValueMin, ValueMax = pre.ValueMax };
        model.Labels = DigitClasses.Names.ToArray();
        model.Training = new TrainingInfo
        {
            Dataset = $"MNIST {res}x{res} + {noneTrain} generated none",
            Epochs = epochs,
            LearningRate = lr,
            Seed = seed,
            WeightInit = init.ToString(),
            TrainSamples = train.Count,
            TestAccuracy = cm.Accuracy,
            DurationSec = Math.Round(total.Elapsed.TotalSeconds, 1),
        };

        string dir = Path.GetDirectoryName(Path.GetFullPath(outPath));
        Directory.CreateDirectory(dir);
        ModelJson.Save(model, outPath);

        string logPath = LogPathFor(outPath);
        log.Save(logPath);

        Console.WriteLine();
        Console.WriteLine($"Saved: {outPath}");
        Console.WriteLine($"Log:   {logPath}");
        return 0;
    }

    /// <summary>models/x.model.json → models/x.log.json</summary>
    public static string LogPathFor(string modelPath)
    {
        const string suffix = ".model.json";
        return modelPath.EndsWith(suffix, StringComparison.OrdinalIgnoreCase)
            ? modelPath[..^suffix.Length] + ".log.json"
            : Path.ChangeExtension(modelPath, ".log.json");
    }

    private static string Bar(int done, int total, int width = 20)
    {
        int filled = (int)((long)done * width / total);
        return "[" + new string('#', filled) + new string('.', width - filled) + "]";
    }
}
