using System.Diagnostics;

using NN.Data;
using NN.Model;
using NN.Solver;

namespace NN.Viewer.Services;

/// <summary>
/// Everything between the drawing and the network's answer:
/// strokes → 28×28 image (MNIST-style) → input vector → forward pass → outputs.
/// Components only display what this class computed.
/// </summary>
public sealed class Recognizer
{
    private readonly CanvasNormalizer normalizer = new CanvasNormalizer();
    private IReadOnlyList<IReadOnlyList<StrokePoint>> strokes = Array.Empty<IReadOnlyList<StrokePoint>>();
    private Preprocessor preprocessor;
    private ILayerView outputLayer;
    private LayerState[] layers = Array.Empty<LayerState>();

    public NetworkModel Model { get; private set; }
    public NeuroNetwork Network { get; private set; }

    /// <summary>Skip MNIST-style normalization and just map the canvas onto 28×28.</summary>
    public bool Raw { get; private set; }

    /// <summary>The 28×28 image after normalization (0..255).</summary>
    public byte[] Image28 { get; private set; } = new byte[28 * 28];

    /// <summary>The network input: Resolution² values in [ValueMin, ValueMax].</summary>
    public double[] Input { get; private set; } = Array.Empty<double>();

    /// <summary>Output layer activations, one per label.</summary>
    public double[] Outputs { get; private set; } = Array.Empty<double>();

    public int Winner { get; private set; } = -1;

    /// <summary>
    /// Every layer with its weights and the values of the last forward pass;
    /// index 0 is the input layer. Buffers are reused between passes.
    /// </summary>
    public IReadOnlyList<LayerState> Layers => layers;

    public bool HasInk { get; private set; }

    public int Resolution => preprocessor?.Resolution ?? 0;

    public double PreprocessMs { get; private set; }
    public double ForwardMs { get; private set; }

    /// <summary>Switch to another model; the current drawing is re-evaluated.</summary>
    public void SetModel(NetworkModel model)
    {
        if (model.Input.Width != model.Input.Height || model.Input.Width > DigitClasses.ImageSize)
            throw new NotSupportedException(
                $"The viewer needs a square input of at most 28×28, the model has {model.Input.Width}×{model.Input.Height}.");

        NeuroNetwork network = NeuroNetwork.FromModel(model);

        Model = model;
        Network = network;
        preprocessor = new Preprocessor(model.Input.Width, model.Input.ValueMin, model.Input.ValueMax);
        outputLayer = network.Layers[network.Layers.Count - 1];
        Input = new double[preprocessor.InputSize];
        Outputs = new double[outputLayer.OutputCount];
        layers = network.Layers.Select(l => new LayerState(l)).ToArray();

        Recompute();
    }

    public void SetStrokes(IReadOnlyList<IReadOnlyList<StrokePoint>> value)
    {
        strokes = value;
        Recompute();
    }

    public void SetRaw(bool value)
    {
        Raw = value;
        Recompute();
    }

    private void Recompute()
    {
        if (Network == null) return;

        Stopwatch sw = Stopwatch.StartNew();
        Image28 = normalizer.Normalize(strokes, Raw);
        HasInk = Image28.Any(b => b > 0);
        preprocessor.Apply(Image28, Input);
        PreprocessMs = sw.Elapsed.TotalMilliseconds;

        sw.Restart();
        Network.ProcessData(Input);
        outputLayer.CopyActivationsTo(Outputs);
        ForwardMs = sw.Elapsed.TotalMilliseconds;

        foreach (LayerState layer in layers)
            layer.Refresh();

        Winner = 0;
        for (int i = 1; i < Outputs.Length; i++)
            if (Outputs[i] > Outputs[Winner]) Winner = i;
    }
}
