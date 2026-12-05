using System;
using System.Collections.Generic;
using System.Text;

using NN.Data;
using NN.Solver;

namespace NN.Trainer;

/// <summary>
/// Counts of (true class, predicted class) pairs.
/// The diagonal holds correct answers; everything else shows which classes get confused.
/// </summary>
public sealed class ConfusionMatrix
{
    private readonly int[,] counts;

    public int ClassCount { get; }

    public int Total { get; private set; }

    public int Correct { get; private set; }

    public double Accuracy => Total == 0 ? 0 : (double)Correct / Total;

    public ConfusionMatrix(int classCount)
    {
        ClassCount = classCount;
        counts = new int[classCount, classCount];
    }

    public int this[int actual, int predicted] => counts[actual, predicted];

    public void Add(int actual, int predicted)
    {
        counts[actual, predicted]++;
        Total++;
        if (actual == predicted) Correct++;
    }

    /// <summary>Share of samples of this class that were recognized correctly (recall).</summary>
    public double ClassAccuracy(int actual)
    {
        int row = 0;
        for (int p = 0; p < ClassCount; p++) row += counts[actual, p];
        return row == 0 ? 0 : (double)counts[actual, actual] / row;
    }

    public string Format(IReadOnlyList<string> names)
    {
        StringBuilder sb = new StringBuilder();
        sb.AppendLine("Confusion matrix (rows = true class, columns = predicted):");

        sb.Append("      ");
        for (int p = 0; p < ClassCount; p++) sb.Append($"{names[p],6}");
        sb.AppendLine();

        for (int a = 0; a < ClassCount; a++)
        {
            sb.Append($"{names[a],6}");
            for (int p = 0; p < ClassCount; p++)
                sb.Append(counts[a, p] == 0 && a != p ? "     ." : $"{counts[a, p],6}");
            sb.AppendLine();
        }

        sb.AppendLine();
        sb.Append("Per-class accuracy:");
        for (int a = 0; a < ClassCount; a++)
            sb.Append($"  {names[a]} {ClassAccuracy(a).Pct(1)}");
        sb.AppendLine();

        return sb.ToString();
    }
}

public static class Evaluation
{
    /// <summary>Run every sample forward and compare the strongest output with the label.</summary>
    public static ConfusionMatrix Evaluate(NeuroNetwork network, IReadOnlyList<LabeledImage> set, Preprocessor pre)
    {
        ILayerView outputLayer = network.Layers[network.Layers.Count - 1];

        double[] input = new double[pre.InputSize];
        double[] output = new double[outputLayer.OutputCount];
        ConfusionMatrix cm = new ConfusionMatrix(outputLayer.OutputCount);

        foreach (LabeledImage sample in set)
        {
            pre.Apply(sample.Pixels, input);
            network.ProcessData(input);
            outputLayer.CopyActivationsTo(output);
            cm.Add(sample.Label, ArgMax(output));
        }

        return cm;
    }

    public static int ArgMax(ReadOnlySpan<double> values)
    {
        int best = 0;
        for (int i = 1; i < values.Length; i++)
            if (values[i] > values[best]) best = i;
        return best;
    }
}

internal static class PercentFormat
{
    /// <summary>0.9113 → "91.13%"</summary>
    public static string Pct(this double share, int decimals = 2) =>
        (share * 100).ToString("F" + decimals) + "%";
}
