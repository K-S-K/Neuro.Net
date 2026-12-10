# Reading a network

How to read what the [viewer](../Product/Viewer.md) shows.

## Contributions, not weights

A weight alone says what a connection **could** do. What it **does** for the current
input is its contribution:

```text
contribution = w · a        weight × activation of the source neuron
z = Σ contributions         the neuron's net input
```

A large weight from a pixel without ink contributes almost nothing (the pixel's
value is 0.01). That is why the viewer draws contributions: the lines change as you
draw, while the weights stay fixed.

- **Green** contributions push the target neuron up, towards 1.
- **Pink** contributions push it down, towards 0.
- **pushes up** and **pushes down** in the hints are the sums of all positive and all
  negative contributions; together they give `z`.

A neuron with `up +5.77, dn -3.65` has `z = 2.12` and outputs `σ(2.12) = 0.89`.

## Why only the strongest lines

Each neuron of the 28×28 model has 784 incoming connections; drawing all 78,400 would
be a grey fog. The top-K setting draws only the strongest few per neuron. The LUT
sliders then adjust visibility: hide weak lines (*low*), or make medium ones fully
visible (*high*).

Line strength is **relative to the strongest line in the same layer**. A bold line
between the last hidden layer and the outputs is not comparable to a bold line from
the input.

## Weight maps of first-layer neurons

A first-layer neuron has one weight per input pixel, so its weights form an image:
the inspector's **weights** heatmap.

- Green areas: ink there pushes the neuron up. Pink areas: ink there pushes it down.
- Some neurons look like stroke or edge detectors; many look like noise. A neuron
  does not need to look meaningful to be useful: the next layer combines them.
- The **weight × current input** map is the weight map masked by the drawing.
  It shows which part of the drawing drives the neuron right now.

Neurons of the same layer have no meaningful order (see
[Weight initialization](WeightInitialization.md)); neighbours are not related.

## Saturated neurons

An orange ring marks a neuron whose output is below 0.01 or above 0.99. In a trained
network on a clear digit, many hidden neurons are saturated: they act as confident
yes/no detectors. Watch them switch while you draw a digit slowly. When a neuron
changes from black to white, a feature it detects has appeared or disappeared.
See [Sigmoid and saturation](SigmoidAndSaturation.md).

## Things to try

- Click the winning output and look at its strongest incoming lines: which hidden
  neurons vote for this digit, and which vote against it?
- Click "none" on an empty canvas: which hidden neurons drive it?
- Hover input cells along a stroke: which first-layer neurons does each pixel push
  hardest?
- Draw a digit slowly and watch which saturated neurons switch.

## History

| Task | What changed |
| --- | --- |
| NN-6 | Written from the NN-4 viewer work |
