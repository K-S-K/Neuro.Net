using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace NN.Trainer;

/// <summary>
/// Per-epoch history of one training run, saved next to the model as *.log.json.
/// Used to compare runs, and later by the Blazor training view.
/// </summary>
public sealed class TrainingLog
{
    public string Model { get; set; }
    public int[] Topology { get; set; }
    public int Resolution { get; set; }
    public double LearningRate { get; set; }
    public int Seed { get; set; }
    public string WeightInit { get; set; }
    public int TrainSamples { get; set; }
    public int TestSamples { get; set; }
    public DateTime StartedUtc { get; set; }
    public List<EpochEntry> Epochs { get; set; } = [];

    public sealed class EpochEntry
    {
        public int Epoch { get; set; }

        /// <summary>Mean squared error over the epoch's training samples (before each update).</summary>
        public double TrainLoss { get; set; }

        public double TestAccuracy { get; set; }

        /// <summary>Accuracy per class, index = class.</summary>
        public double[] ClassAccuracy { get; set; }

        public double DurationSec { get; set; }

        public double SamplesPerSec { get; set; }
    }

    public void Save(string path)
    {
        JsonSerializerOptions options = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = true,
        };
        File.WriteAllText(path, JsonSerializer.Serialize(this, options));
    }
}
