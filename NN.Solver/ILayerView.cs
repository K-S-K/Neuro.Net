using System;

namespace NN.Solver;

/// <summary>
/// Read-only view of one layer: sizes, weights and the values
/// computed by the most recent forward pass.
/// </summary>
/// <remarks>
/// <see cref="NeuroNetwork.ProcessData"/> runs the whole forward pass synchronously,
/// so after it returns every layer holds values from that same pass.
/// The <c>Copy…To</c> methods write into a caller-owned buffer, so a render loop
/// can reuse one buffer per layer and allocate nothing per frame.
/// </remarks>
public interface ILayerView
{
    /// <summary>1-based layer number (1 = input layer).</summary>
    int LayerID { get; }

    LayerRole Role { get; }

    ActivationFooType Activation { get; }

    int InputCount { get; }

    int OutputCount { get; }

    /// <summary>False for the input layer, which only passes values through.</summary>
    bool HasWeights { get; }

    /// <summary>Weight of the connection from input <paramref name="inNeuron"/> to output <paramref name="outNeuron"/>.</summary>
    double GetWeight(int outNeuron, int inNeuron);

    /// <summary>Copy all weights, row-major [out, in]. Target length must be at least InputCount * OutputCount.</summary>
    void CopyWeightsTo(Span<double> target);

    /// <summary>Copy the layer outputs (after the activation function). Target length ≥ OutputCount.</summary>
    void CopyActivationsTo(Span<double> target);

    /// <summary>Copy the weighted sums (before the activation function). Target length ≥ OutputCount.</summary>
    void CopyNetInputsTo(Span<double> target);
}
