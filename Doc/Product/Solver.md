# Solver

The network itself: a handmade feedforward network with sigmoid neurons, trained by
backpropagation with gradient descent. Projects: `NN.Solver`, `NN.Matrix`.

## Structure

```text
Inputs ──► [ Layer 1: Input ] ──► [ Layers 2..N-1: Hidden ] ──► [ Layer N: Output ] ──► Outputs
```

| Class | Role |
| --- | --- |
| `NeuroNetwork` | Wires the layers together; `ProcessData`, `Train`, `Seed`, `ToModel`, `FromModel` |
| `NeuroLayer` | One layer: weight matrix, forward and backward pass; implements `ILayerView` |
| `NeuroItem` | One neuron: weighted sum, activation, output |
| `ILayerView` | Read-only view of a layer for inspection and visualization |
| `Matrix` (`NN.Matrix`) | 2-D matrix with multiplication, transposition and XML serialization |

Layers are chained with C# events (`NeuroImpulse`): when a layer finishes its forward
pass it raises an event, and the next layer's `ProcessData` is subscribed to it.
The whole forward pass is synchronous, so when `ProcessData` returns, every layer
holds values from that same pass.

The **input layer** only passes values through: it has no weights
(`HasWeights` is false).

## Forward pass

For every neuron `i` of a non-input layer:

```text
z_i = Σ_j w[i,j] · a_j          net input (weighted sum of the previous layer's outputs a_j)
a_i = σ(z_i) = 1 / (1 + e^−z_i)  activation (output)
```

There is no bias yet ([NN-8](../Dev/Backlog/NN-8-bias.md) adds it).

## Training

One step of `Train(inputs, targets, learningRate)`:

1. Forward pass.
2. Output error: `e_i = target_i − a_i`.
3. Delta, scaled by the sigmoid derivative: `δ_i = e_i · a_i · (1 − a_i)`.
4. Weight update: `w[i,j] += learningRate · δ_i · a_j`.
5. Error for the previous layer: `e_j = Σ_i w[i,j] · δ_i` (that is, `Wᵀ · δ`).

Steps 3–5 repeat back to the first hidden layer. The error is not propagated into
the input layer, which has nothing to learn (`computePreviousErrors: false`).

`Train` accepts inputs either as `NeuroSignal` lists or as a `ReadOnlySpan<double>`;
both share the same backpropagation code.

## Weight initialization

`Seed(seed, init)` makes runs reproducible and chooses the initial weights:

| Mode | Distribution | Use |
| --- | --- | --- |
| `ScaledNormal` (default) | normal, mean 0, standard deviation `1/√inputs` | any layer size; needed for MNIST-sized layers |
| `Uniform` | uniform in `[−0.5, 0.5]` | tiny networks; the XOR tests use it |

Why this matters, with our measurements, is in
[Weight initialization](../Theory/WeightInitialization.md).

## Inspecting layers

`NeuroNetwork.Layers` returns every layer as an `ILayerView`:

| Member | Meaning |
| --- | --- |
| `LayerID`, `Role`, `Activation` | 1-based number, Input / Hidden / Output, activation type |
| `InputCount`, `OutputCount`, `HasWeights` | sizes; false for the input layer |
| `GetWeight(out, in)`, `CopyWeightsTo(span)` | weights, row-major `[out, in]` |
| `CopyActivationsTo(span)` | outputs after the activation of the last forward pass |
| `CopyNetInputsTo(span)` | weighted sums `z` before the activation |

The `Copy…To` methods write into a buffer owned by the caller, so a render loop can
reuse buffers and allocate nothing per frame. The viewer relies on this.

## Saving and loading

`ToModel()` creates a `NetworkModel` (see [Model format](ModelFormat.md));
`NeuroNetwork.FromModel(model)` builds a network from one. `FromModel` rejects models
with biases or with an activation other than `sigmoid`, because the solver does not
support them yet.

## Tests

- **XOR** (`XorTrain_Converges`): a `2 → 4 → 1` network learns XOR in 30,000 steps,
  in under 50 ms. XOR is not linearly separable, so it needs the hidden layer.
- **Initialization** (`WeightInit_ScaledNormalKeepsNetInputsSmall`): measures the
  spread of net inputs and the share of saturated neurons for both modes.
- Layer views, weight setters and their dimension checks, model round trips.

## History

| Task | What changed |
| --- | --- |
| before NN-4 | Matrix, layers, forward pass, backpropagation, XOR test |
| NN-4 | `ILayerView`; `ScaledNormal` initialization (the new default); input layer without weights; span-based `ProcessData` and `Train`; `Seed`; `ToModel` and `FromModel` |
| NN-6 | Document created |
