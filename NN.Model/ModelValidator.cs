using System;

namespace NN.Model;

/// <summary>
/// Thrown when a model file or object is structurally invalid.
/// </summary>
public class ModelFormatException : Exception
{
    public ModelFormatException(string message) : base(message) { }
    public ModelFormatException(string message, Exception inner) : base(message, inner) { }
}

/// <summary>
/// Structural checks for <see cref="NetworkModel"/>.
/// Catches broken files at load time instead of crashing later.
/// </summary>
public static class ModelValidator
{
    public static void Validate(NetworkModel model)
    {
        if (model == null)
            throw new ModelFormatException("Model is null.");

        if (model.Format != NetworkModel.FormatName)
            throw new ModelFormatException(
                $"Unknown format '{model.Format}', expected '{NetworkModel.FormatName}'.");

        if (model.Version < 1 || model.Version > NetworkModel.CurrentVersion)
            throw new ModelFormatException(
                $"Unsupported format version {model.Version}; this library reads up to {NetworkModel.CurrentVersion}.");

        if (model.Input == null)
            throw new ModelFormatException("Missing 'input' section.");

        if (model.Input.Width <= 0 || model.Input.Height <= 0)
            throw new ModelFormatException(
                $"Input size must be positive, got {model.Input.Width}x{model.Input.Height}.");

        if (model.Layers == null || model.Layers.Count == 0)
            throw new ModelFormatException("Model has no layers.");

        int expectedInputs = model.Input.Size;

        for (int idx = 0; idx < model.Layers.Count; idx++)
        {
            LayerModel layer = model.Layers[idx];
            string where = $"Layer {idx}";

            if (layer == null)
                throw new ModelFormatException($"{where} is null.");

            if (layer.Inputs != expectedInputs)
                throw new ModelFormatException(idx == 0
                    ? $"{where}: inputs = {layer.Inputs}, but input size is {model.Input.Width}x{model.Input.Height} = {expectedInputs}."
                    : $"{where}: inputs = {layer.Inputs}, but previous layer has {expectedInputs} outputs.");

            if (layer.Outputs <= 0)
                throw new ModelFormatException($"{where}: outputs must be positive, got {layer.Outputs}.");

            if (string.IsNullOrWhiteSpace(layer.Activation))
                throw new ModelFormatException($"{where}: activation is missing.");

            int expectedWeights = layer.Inputs * layer.Outputs;
            if (layer.Weights == null || layer.Weights.Length != expectedWeights)
                throw new ModelFormatException(
                    $"{where}: expected {layer.Inputs} x {layer.Outputs} = {expectedWeights} weights, got {layer.Weights?.Length ?? 0}.");

            CheckFinite(layer.Weights, $"{where} weights");

            if (layer.Biases != null)
            {
                if (layer.Biases.Length != layer.Outputs)
                    throw new ModelFormatException(
                        $"{where}: expected {layer.Outputs} biases, got {layer.Biases.Length}.");

                CheckFinite(layer.Biases, $"{where} biases");
            }

            expectedInputs = layer.Outputs;
        }

        if (model.Labels == null || model.Labels.Length != expectedInputs)
            throw new ModelFormatException(
                $"Expected {expectedInputs} labels (one per output neuron), got {model.Labels?.Length ?? 0}.");
    }

    private static void CheckFinite(double[] values, string what)
    {
        for (int i = 0; i < values.Length; i++)
            if (!double.IsFinite(values[i]))
                throw new ModelFormatException(
                    $"{what}[{i}] = {values[i]} — training probably diverged.");
    }
}
