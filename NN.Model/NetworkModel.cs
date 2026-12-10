using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace NN.Model;

/// <summary>
/// Serializable description of a trained network: topology, weights and metadata.
/// Pure data — no behaviour, no dependency on the solver.
/// </summary>
public class NetworkModel
{
    /// <summary>Format marker written to every file.</summary>
    public const string FormatName = "neuro-net-model";

    /// <summary>Format version this library writes and can read.</summary>
    public const int CurrentVersion = 1;

    public string Format { get; set; } = FormatName;
    public int Version { get; set; } = CurrentVersion;

    /// <summary>Free-form model name, e.g. "mnist16-20-20-11".</summary>
    public string Name { get; set; }

    public DateTime CreatedUtc { get; set; }

    /// <summary>How the input vector is laid out and scaled.</summary>
    public InputSpec Input { get; set; }

    /// <summary>Meaning of each output neuron, one entry per output.</summary>
    public string[] Labels { get; set; }

    /// <summary>
    /// Trainable layers, from the first hidden layer to the output layer.
    /// The input layer is implicit: its size is <see cref="InputSpec.Size"/>.
    /// </summary>
    public List<LayerModel> Layers { get; set; } = [];

    /// <summary>How this model was trained. Optional.</summary>
    public TrainingInfo Training { get; set; }
}

/// <summary>
/// Input vector description. Pixels are stored row by row: index = y * Width + x.
/// </summary>
public class InputSpec
{
    public int Width { get; set; }
    public int Height { get; set; }

    /// <summary>Value that represents "no ink" after scaling.</summary>
    public double ValueMin { get; set; }

    /// <summary>Value that represents "full ink" after scaling.</summary>
    public double ValueMax { get; set; }

    /// <summary>Total number of inputs.</summary>
    [JsonIgnore]
    public int Size => Width * Height;
}

/// <summary>
/// One fully connected (dense) layer.
/// </summary>
public class LayerModel
{
    public int Inputs { get; set; }
    public int Outputs { get; set; }

    /// <summary>Activation function name, e.g. "sigmoid".</summary>
    public string Activation { get; set; }

    /// <summary>
    /// Weight matrix in row-major order: weights[o * Inputs + i] connects
    /// input i to output neuron o. Length = Inputs * Outputs.
    /// </summary>
    public double[] Weights { get; set; }

    /// <summary>One bias per output neuron, or null when the layer has no bias.</summary>
    public double[] Biases { get; set; }
}

/// <summary>
/// Training metadata. Every field is optional.
/// </summary>
public class TrainingInfo
{
    public string Dataset { get; set; }
    public int? Epochs { get; set; }
    public double? LearningRate { get; set; }
    public int? Seed { get; set; }
    public string WeightInit { get; set; }
    public int? TrainSamples { get; set; }
    public double? TestAccuracy { get; set; }
    public double? DurationSec { get; set; }
}
