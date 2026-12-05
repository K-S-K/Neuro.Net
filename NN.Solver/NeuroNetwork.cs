using System;
using System.Collections.Generic;
using System.Linq;

using NN.Model;

namespace NN.Solver;

public class NeuroNetwork
{
    #region -> Events
    public event NeuroImpulseDelegate NeuroImpulse;
    #endregion


    #region -> Data
    private readonly List<NeuroLayer> layers;

    private readonly NeuroLayer layerFirst;
    private readonly NeuroLayer layerLast;
    #endregion


    #region -> Properties
    /// <summary>
    /// Dendrites terminal — feed your input values here
    /// </summary>
    public IEnumerable<INeuroTransmitter> Dendrites { get; private set; }

    /// <summary>
    /// Axon terminal — read the network's output values here
    /// </summary>
    public IEnumerable<INeuroTransmitter> SynapticKnobs { get; private set; }

    /// <summary>
    /// Read-only view of every layer, input layer first.
    /// Valid after <see cref="ProcessData"/>: all layers hold values from the same pass.
    /// </summary>
    public IReadOnlyList<ILayerView> Layers { get; }
    #endregion


    #region -> Methods
    /// <summary>
    /// Run a forward pass and fire NeuroImpulse with the result.
    /// </summary>
    public void ProcessData(IEnumerable<INeuroTransmitter> incoming)
    {
        layerFirst.ProcessData(incoming);
    }

    /// <summary>
    /// Run one training step: forward pass then back propagation.
    /// </summary>
    /// <param name="inputs">Input signals</param>
    /// <param name="targets">Desired output values, one per output neuron</param>
    /// <param name="learningRate">Learning rate (default 0.3)</param>
    public void Train(IEnumerable<INeuroTransmitter> inputs, double[] targets, double learningRate = 0.3)
    {
        ProcessData(inputs);
        Backpropagate(targets, learningRate);
    }

    /// <summary>
    /// Run a forward pass on plain values: input[i] goes to input neuron i.
    /// No per-call allocation of signal objects.
    /// </summary>
    public void ProcessData(ReadOnlySpan<double> input)
    {
        layerFirst.ProcessData(input);
    }

    /// <summary>
    /// Run one training step on plain values: forward pass then back propagation.
    /// </summary>
    public void Train(ReadOnlySpan<double> input, ReadOnlySpan<double> targets, double learningRate = 0.3)
    {
        ProcessData(input);
        Backpropagate(targets, learningRate);
    }

    /// <summary>
    /// Re-randomize all trainable weights using the given seed.
    /// Useful for reproducible experiments.
    /// </summary>
    public void Seed(int seed, WeightInit init = WeightInit.ScaledNormal)
    {
        Random rnd = new Random(seed);
        foreach (NeuroLayer layer in layers)
            layer.RandomizeWeights(rnd, init);
    }

    /// <summary>
    /// Export topology and weights. Metadata gets neutral defaults —
    /// input as a 1-row vector, labels "0".."n-1", no training info —
    /// set them on the returned object before saving.
    /// </summary>
    public NetworkModel ToModel()
    {
        NetworkModel model = new NetworkModel
        {
            CreatedUtc = DateTime.UtcNow,
            Input = new InputSpec
            {
                Width = layerFirst.InputCount,
                Height = 1,
                ValueMin = 0.0,
                ValueMax = 1.0,
            },
            Labels = Enumerable.Range(0, layerLast.OutputCount).Select(i => i.ToString()).ToArray(),
        };

        foreach (NeuroLayer layer in layers.Skip(1))
        {
            double[] w = new double[layer.InputCount * layer.OutputCount];
            layer.CopyWeightsTo(w);

            model.Layers.Add(new LayerModel
            {
                Inputs = layer.InputCount,
                Outputs = layer.OutputCount,
                Activation = ActivationName(layer.Activation),
                Weights = w,
                Biases = null,
            });
        }

        return model;
    }

    /// <summary>
    /// Build a network from a model. The model is validated first.
    /// </summary>
    /// <exception cref="ModelFormatException">The model is broken.</exception>
    /// <exception cref="NotSupportedException">The model needs something this solver can't do yet (bias, other activations).</exception>
    public static NeuroNetwork FromModel(NetworkModel model)
    {
        ModelValidator.Validate(model);

        for (int idx = 0; idx < model.Layers.Count; idx++)
        {
            LayerModel lm = model.Layers[idx];

            if (lm.Biases != null)
                throw new NotSupportedException($"Layer {idx} has biases; bias is not supported by the solver yet.");

            if (lm.Activation != ActivationName(ActivationFooType.Sigmoid))
                throw new NotSupportedException($"Layer {idx}: activation '{lm.Activation}' is not supported, only 'sigmoid'.");
        }

        int[] sizes = new[] { model.Input.Size }
            .Concat(model.Layers.Select(l => l.Outputs))
            .ToArray();

        NeuroNetwork network = new NeuroNetwork(sizes);

        for (int idx = 0; idx < model.Layers.Count; idx++)
            network.layers[idx + 1].SetWeights(model.Layers[idx].Weights);

        return network;
    }
    #endregion


    #region -> Implementation
    private void Backpropagate(ReadOnlySpan<double> targets, double learningRate)
    {
        if (targets.Length != layerLast.OutputCount)
            throw new ArgumentException($"Expected {layerLast.OutputCount} targets, got {targets.Length}.");

        double[] errors = new double[targets.Length];
        int i = 0;
        foreach (INeuroTransmitter knob in layerLast.SynapticKnobs)
        {
            errors[i] = targets[i] - knob.Value;
            i++;
        }

        // layers[0] is the passthrough input layer — nothing to train there.
        // layers[1] is the first trainable layer: its "previous errors" would go
        // to the input layer, so they are not computed.
        for (int idx = layers.Count - 1; idx >= 1; idx--)
            errors = layers[idx].Backpropagate(errors, learningRate, computePreviousErrors: idx > 1);
    }

    private static string ActivationName(ActivationFooType activation) => activation switch
    {
        ActivationFooType.Sigmoid => "sigmoid",
        ActivationFooType.Identity => "identity",
        _ => throw new ArgumentOutOfRangeException(nameof(activation), activation, null),
    };
    #endregion


    #region -> Ctor
    /// <summary>
    /// Classic 3-3-3 network with the original hardcoded weights
    /// (kept so existing tests still pass).
    /// </summary>
    public NeuroNetwork() : this(3, 3, 3)
    {
        layers[1].SetWeights(new[,] {
                { 0.9, 0.3, 0.4 },
                { 0.2, 0.8, 0.2 },
                { 0.1, 0.5, 0.6 }
            });
        layers[2].SetWeights(new[,] {
                { 0.3, 0.7, 0.5 },
                { 0.6, 0.5, 0.2 },
                { 0.8, 0.1, 0.9 }
            });
    }

    /// <summary>
    /// Configurable network. Pass layer sizes from input to output,
    /// e.g. <c>new NeuroNetwork(2, 4, 1)</c> for a 2-input, 4-hidden, 1-output network.
    /// </summary>
    public NeuroNetwork(params int[] layerSizes)
    {
        if (layerSizes == null || layerSizes.Length < 2)
            throw new ArgumentException("Provide at least 2 layer sizes (input + output).");

        layers = new List<NeuroLayer>();

        for (int idx = 0; idx < layerSizes.Length; idx++)
        {
            int id = idx + 1;
            int countIn = idx == 0 ? layerSizes[0] : layerSizes[idx - 1];
            int countOut = layerSizes[idx];

            LayerRole role =
                idx == 0 ? LayerRole.Input :
                idx == layerSizes.Length - 1 ? LayerRole.Output :
                LayerRole.Inner;

            NeuroLayer layer = new NeuroLayer(id, countIn, countOut, role);

            if (layers.Count > 0)
                layers[layers.Count - 1].NeuroImpulse += layer.ProcessData;

            layers.Add(layer);
        }

        layerFirst = layers[0];
        layerLast = layers[layers.Count - 1];

        Layers = layers.AsReadOnly();

        Dendrites = layerFirst.Dendrites;
        SynapticKnobs = layerLast.SynapticKnobs;

        layerLast.NeuroImpulse += knobs => NeuroImpulse?.Invoke(knobs);
    }
    #endregion
}
