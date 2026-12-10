# Model format

How a trained network is stored. Project: `NN.Model`.

## Files

| File | Content |
| --- | --- |
| `<name>.model.json` | The model: topology, weights, labels, input settings, training info |
| `<name>.log.json` | The training log, per epoch (written by [Trainer](Trainer.md)) |

The reference models live in `models/` and are committed:

| Model | Size |
| --- | --- |
| `mnist16-20-20-11.model.json` | 0.2 MB |
| `mnist28-100-11.model.json` | 3.0 MB |

## Example

```json
{
  "format": "neuro-net-model",
  "version": 1,
  "name": "mnist16-20-20-11",
  "createdUtc": "2026-12-05T14:00:00Z",
  "input": { "width": 16, "height": 16, "valueMin": 0.01, "valueMax": 1.0 },
  "labels": ["0", "1", "2", "3", "4", "5", "6", "7", "8", "9", "none"],
  "layers": [
    { "inputs": 256, "outputs": 20, "activation": "sigmoid", "weights": [0.0132, -0.0871], "biases": null }
  ],
  "training": { "dataset": "MNIST-16", "epochs": 5, "learningRate": 0.1, "seed": 42 }
}
```

## Fields

| Field | Meaning |
| --- | --- |
| `format`, `version` | Always `neuro-net-model`, version `1` |
| `name`, `createdUtc` | Model name and creation time |
| `input` | Input image size and the value range of inputs. The input layer is implicit: its size is `width × height`. The viewer prepares live input with exactly these settings |
| `labels` | One label per output neuron, in order |
| `layers` | One entry per layer with weights (the input layer has none) |
| `layers[].weights` | Flat, row-major: `weights[o * inputs + i]` connects input `i` to output neuron `o` |
| `layers[].biases` | Reserved, always `null` until [NN-8](../Dev/Backlog/NN-8-bias.md) |
| `training` | Optional: dataset, epochs, learning rate, seed, test accuracy |

## Validation

`ModelJson.Load` and `ModelJson.Deserialize` validate every file (`ModelValidator`)
and throw `ModelFormatException` with a clear message:

- format and version;
- positive sizes, and a layer chain where each layer's `inputs` equals the previous
  layer's `outputs`;
- weight and bias counts;
- number of labels equals the number of outputs;
- all numbers finite: a `NaN` or infinite weight means training diverged, and the
  message says so.

## Implementation notes

- JSON property names are camelCase; reading is case-insensitive.
- Serialization uses System.Text.Json **source generation** (`ModelJsonContext`).
  Reflection-based serialization can break when the Blazor viewer is trimmed in a
  Release build; generated code cannot.
- Files are written compact by default, or indented on request.

## History

| Task | What changed |
| --- | --- |
| NN-4 | Format introduced: JSON, validation, reference models; source generation for the viewer |
| NN-6 | Document created |
