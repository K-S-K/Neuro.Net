using System;
using System.Collections.Generic;

using NN.Data;
using NN.Model;
using NN.Solver;

namespace NN.Trainer;

/// <summary>
/// <c>eval --model path</c> — load a saved model and evaluate it on the test set.
/// </summary>
public static class EvalCommand
{
    public static int Run(CommandLine cl)
    {
        string modelPath = cl.GetString("model", null);
        string dataDir = cl.GetString("data", Program.DefaultDataDir);
        int noneTest = cl.GetInt("none-test", DigitDataset.DefaultNoneTest);
        cl.EnsureAllUsed();

        if (modelPath == null)
            throw new UsageException("eval needs --model <path>.");

        NetworkModel model = ModelJson.Load(modelPath);

        if (model.Input.Width != model.Input.Height)
            throw new InvalidOperationException($"Expected a square input, got {model.Input.Width}x{model.Input.Height}.");
        if (model.Labels.Length != DigitClasses.Count)
            throw new InvalidOperationException($"Expected {DigitClasses.Count} outputs (digits + none), got {model.Labels.Length}.");

        NeuroNetwork network = NeuroNetwork.FromModel(model);
        Preprocessor pre = new Preprocessor(model.Input.Width, model.Input.ValueMin, model.Input.ValueMax);

        List<LabeledImage> test = DigitDataset.LoadTest(dataDir, noneTest);

        Console.WriteLine($"Model: {model.Name}  ({modelPath})");
        if (model.Training != null)
            Console.WriteLine($"Trained: {model.Training.Dataset}, {model.Training.Epochs} epoch(s), lr {model.Training.LearningRate}, seed {model.Training.Seed}");

        ConfusionMatrix cm = Evaluation.Evaluate(network, test, pre);

        Console.WriteLine($"Test accuracy: {cm.Accuracy.Pct()} on {cm.Total} samples");
        Console.WriteLine();
        Console.Write(cm.Format(model.Labels));
        return 0;
    }
}
