# Weight initialization

## Why weights start random

If all weights started equal, all neurons of a layer would compute the same thing,
receive the same updates, and stay identical forever. Random starting weights
**break the symmetry**, so each neuron can specialize.

A related fact: the neurons of a hidden layer have no natural order. Swap two of them
together with their weights, and the network computes exactly the same function.
This is called **permutation symmetry**. That is why "neuron 7" of one trained network
has nothing to do with "neuron 7" of another, even with the same topology.

## Why the scale matters

A neuron's net input is a sum of many random terms: `z = Σ w_j · a_j`. The more inputs,
the wider the spread of `z`. If the spread is large, many neurons start
[saturated](SigmoidAndSaturation.md) and barely learn.

For `n` inputs of size about 1 and random weights of standard deviation `s`, the
spread of `z` grows like `s · √n`. To keep it the same for any layer size, scale the weights by
`1 / √n`. This is the idea behind the standard schemes (LeCun, Xavier/Glorot).

## Our experiment

The test `WeightInit_ScaledNormalKeepsNetInputsSmall` builds a `784 → 100 → 10`
network (784 inputs, as for a 28×28 image), feeds it random input values between 0
and 1, and measures the 100 hidden neurons before any training. Here a neuron counts
as saturated when its sigmoid derivative is below 0.05, that is, its output is below
0.05 or above 0.95:

| Mode | Weights | Spread of z (std) | Saturated neurons |
| --- | --- | --- | --- |
| `Uniform` | uniform in `[−0.5, 0.5]` | 4.60 | 61% |
| `ScaledNormal` | normal, std `1/√784` | 0.56 | 0% |

With `Uniform`, most neurons start with an output stuck near 0 or 1. With
`ScaledNormal`, all of them start in the steep middle of the sigmoid, where learning
is fastest. `ScaledNormal` is the default, and both reference MNIST models use it.

## The opposite surprise: XOR

The tiny XOR network (`2 → 4 → 1`) learns with `Uniform` but gets stuck with an output
of about 0.502 for every input when initialized with `ScaledNormal`. The XOR tests
use `Uniform`.

We have not investigated why yet. Two hypotheses to check:

- Without a bias, every neuron's decision boundary passes through the origin, and the
  input `(0, 0)` always gives `z = 0` and an output of 0.5 in every hidden neuron,
  whatever the weights. The network has fewer ways to separate the four cases.
- With only 4 hidden neurons, the network depends heavily on its starting point; some
  starting points lead into a flat region where the error stops decreasing.

We will repeat this experiment with biases in [NN-8](../Dev/Backlog/NN-8-bias.md).

**Lesson:** no initialization is best for every network. Small networks are sensitive
to the exact starting point; for large layers, scaling by `1/√n` is essential.

## History

| Task | What changed |
| --- | --- |
| NN-6 | Written from the NN-4 measurements and discussions |
