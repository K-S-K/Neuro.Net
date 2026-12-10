# NN-8: Bias in layers

| Priority | Size | Depends on |
| --- | --- | --- |
| 1 | S | — |

## Goal

Every non-input neuron gets a trainable bias `b`, so it computes `z = Σ w·a + b`
instead of `z = Σ w·a`.

## Why

- Without a bias, a neuron's decision boundary must pass through the origin. With a
  bias it can shift. We want to see what this changes in practice, not only in theory.
- Repeat the XOR experiment: today XOR converges with `Uniform` weights but gets
  stuck at 0.502 with `ScaledNormal`. Does a bias change that?
- Compare MNIST accuracy and training speed of the reference models with and without
  biases.

## Scope

- `NeuroLayer`: bias vector, forward pass, backpropagation update
  (`b += lr · delta`), initialization.
- `ILayerView`: read access to biases.
- `NeuroNetwork`: `ToModel` and `FromModel` with biases. `FromModel` currently throws
  `NotSupportedException` for biases.
- Model format: fill the existing `biases` field. Old models without biases still load.
- `NN.Trainer`: an option to train with or without biases.
- Viewer: show `b` in the neuron hint and the inspector (`z = Σ w·a + b`).
- Retrain both reference models and update their results.

## Out of scope

- Other activation functions.
- Other bias initialization schemes beyond the one we choose (zero or small random).

## Open questions

- Initialize biases with zero or with small random values?
- Should the input pixel value floor of 0.01 stay? It exists partly because a zero
  input never trains its weight. A bias does not change that, but it is worth discussing.
- Keep a "no bias" mode permanently for comparison, or only for the experiment?

## Done when

- Forward pass and backpropagation use biases; unit tests cover both.
- XOR and MNIST experiments are run and their results recorded.
- Old bias-free model files still load and give the same answers.
- The viewer shows biases.

## Documentation

- `Doc/Product/Solver.md` (update: forward pass, training, biases)
- `Doc/Product/ModelFormat.md` (update: `biases`)
- `Doc/Product/Viewer.md` (update: bias in the hint and inspector)
- `Doc/Theory/Bias.md` (new: what a bias does, our experiments and results)
