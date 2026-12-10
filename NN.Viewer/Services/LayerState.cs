using NN.Solver;

namespace NN.Viewer.Services;

/// <summary>
/// One layer as the viewer sees it: weights copied once per model,
/// activations and net inputs copied after every forward pass.
/// </summary>
public sealed class LayerState
{
    /// <summary>Sigmoid output below this or above 1 − this counts as saturated.</summary>
    public const double SaturationMargin = 0.01;

    public LayerState(ILayerView view)
    {
        View = view;
        Activations = new double[view.OutputCount];

        if (view.HasWeights)
        {
            NetInputs = new double[view.OutputCount];
            Weights = new double[view.OutputCount * view.InputCount];
            view.CopyWeightsTo(Weights);
        }
    }

    public ILayerView View { get; }

    public int Count => View.OutputCount;

    /// <summary>Layer outputs after the activation function.</summary>
    public double[] Activations { get; }

    /// <summary>Weighted sums before the activation function; null for the input layer.</summary>
    public double[] NetInputs { get; }

    /// <summary>Row-major [out, in]; null for the input layer.</summary>
    public double[] Weights { get; }

    /// <summary>The weights coming into neuron <paramref name="neuron"/>, one per neuron of the previous layer.</summary>
    public ReadOnlySpan<double> IncomingWeights(int neuron) =>
        Weights.AsSpan(neuron * View.InputCount, View.InputCount);

    public bool IsSaturated(int neuron) =>
        Weights != null && (Activations[neuron] < SaturationMargin || Activations[neuron] > 1 - SaturationMargin);

    internal void Refresh()
    {
        View.CopyActivationsTo(Activations);
        if (NetInputs != null)
            View.CopyNetInputsTo(NetInputs);
    }
}
