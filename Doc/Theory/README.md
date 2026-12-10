# Theory

What we learned while building Neuro.Net: ideas from neural network theory and
practice, explained on this project, with our own experiments and numbers.
Each document stands on its own, but this reading order builds up step by step:

| # | Document | Question it answers |
| --- | --- | --- |
| 1 | [Sigmoid and saturation](SigmoidAndSaturation.md) | What does a neuron compute, and when does it stop learning? |
| 2 | [Weight initialization](WeightInitialization.md) | Why do the starting weights decide whether a network learns at all? |
| 3 | [Input normalization](InputNormalization.md) | Why must live input be prepared exactly like the training data? |
| 4 | [Out-of-distribution input](OutOfDistribution.md) | What does a network say about something it has never seen? |
| 5 | [Evaluation](Evaluation.md) | How do we know how good a network is, and where it fails? |
| 6 | [Reading a network](ReadingANetwork.md) | How to read the viewer: lines, colours, saturation, weight maps |

## Glossary

| Term | Meaning |
| --- | --- |
| Activation `a` | A neuron's output, after the activation function |
| Net input `z` | The weighted sum of a neuron's inputs, before the activation function |
| Weight `w` | The strength of a connection; learned during training |
| Bias `b` | A learned offset added to `z`; not implemented yet ([NN-8](../Dev/Backlog/NN-8-bias.md)) |
| Contribution | `w · a`: how much one input pushes one neuron |
| Epoch | One pass over the whole training set |
| Learning rate | How big each weight update step is |
| Loss | How wrong the network is on average; training lowers it |
| Saturation | A sigmoid neuron with `z` far from 0: its output is stuck near 0 or 1 and it learns very slowly |
| Distribution shift | Input at use time differs from the training data |
| Out-of-distribution | Input unlike anything in the training data |
| Label noise | Training examples with wrong or ambiguous labels |

## History

| Task | What changed |
| --- | --- |
| NN-6 | Theory folder created from what we learned in NN-4 |
