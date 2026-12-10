# Sigmoid and saturation

## What a neuron computes

A neuron adds up its inputs, each multiplied by a weight, and squashes the sum with
an activation function:

```text
z = Σ w_j · a_j          net input
a = σ(z)                 activation (output)
σ(z) = 1 / (1 + e^−z)    sigmoid
```

The sigmoid turns any number into a value between 0 and 1: large negative `z` gives
almost 0, large positive `z` gives almost 1, and `z = 0` gives exactly 0.5.

![Sigmoid, its derivative, and the saturated zones](img/sigmoid-saturation.svg)

## How fast a neuron can learn

Training changes each weight in proportion to the **derivative** of the activation:

```text
σ′(z) = σ(z) · (1 − σ(z))
Δw = learningRate · error · σ′(z) · input
```

The derivative is largest at `z = 0` (0.25) and almost zero far from it.
At `z = ±4.6` the output is already 0.01 or 0.99, and the derivative is below 0.01:
**25 times smaller** than at the centre. Weight updates shrink by the same factor.

## Saturation

A neuron whose `z` is far from 0 is **saturated**. Its output barely changes when its
inputs change, so it carries little information, and it learns very slowly, because
`σ′` multiplies every update.

Saturation is not always bad. A trained network often has confident neurons that are
"on" (near 1) or "off" (near 0) for a given input; that is a decision. The problem is
saturation **at the start of training**, before the neuron has learned anything:
then it may never learn. See [Weight initialization](WeightInitialization.md).

## Targets 0.01 and 0.99

The sigmoid reaches 0 and 1 only at infinity. If we trained towards exactly 0 and 1,
the error would never become zero, and training would keep pushing the weights to grow
without limit, deeper and deeper into saturation. So the trainer uses targets 0.01
and 0.99, which correspond to `z = ±4.6`.

## In this project

- The viewer marks a neuron as saturated (orange ring) when its activation is below
  0.01 or above 0.99, which is the same `|z| > 4.6`.
- Draw a clear digit in the viewer: many hidden neurons of the trained network are
  saturated. They act as confident yes/no detectors for this input.
- On an untrained network with `Uniform` initialization, 61% of the hidden neurons
  behind a 784-pixel input start with an output below 0.05 or above 0.95, before
  training has even begun (see [Weight initialization](WeightInitialization.md)).

## History

| Task | What changed |
| --- | --- |
| NN-6 | Written from the NN-4 discussions |
