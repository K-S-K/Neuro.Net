# Trainer

A console app that downloads the data, trains networks and evaluates them.
Project: `NN.Trainer`.

## Commands

Run from the repository root, so the default paths resolve:

```bash
dotnet run -c Release --project NN.Trainer -- download
dotnet run -c Release --project NN.Trainer -- train
dotnet run -c Release --project NN.Trainer -- train --res 28 --layers 100
dotnet run -c Release --project NN.Trainer -- eval --model models/mnist16-20-20-11.model.json
dotnet run --project NN.Trainer -- help
```

| Command | What it does |
| --- | --- |
| `download` | Downloads MNIST into `data/mnist/` and verifies the checksums |
| `train` | Trains a network and saves the model and its log |
| `eval` | Evaluates a saved model on the test set |

### `train` options

| Option | Meaning | Default |
| --- | --- | --- |
| `--res <n>` | Input resolution, 16 or 28 | 16 |
| `--layers <a,b,…>` | Hidden layer sizes | 20,20 |
| `--epochs <n>` | Passes over the training set | 5 |
| `--lr <x>` | Learning rate | 0.1 |
| `--seed <n>` | Random seed | 42 |
| `--init <mode>` | `ScaledNormal` or `Uniform` | `ScaledNormal` |
| `--none-train <n>` | Generated "none" training samples | 6000 |
| `--none-test <n>` | Generated "none" test samples | 1000 |
| `--data <dir>` | Data folder | `data/mnist` |
| `--out <path>` | Model file | `models/mnist<res>-<layers>-11.model.json` |

An unknown or misspelled option is an error, not silently ignored.
Numbers are printed and parsed with a dot, whatever the system locale.

## Training

- Targets are **0.01 and 0.99**, not 0 and 1: a sigmoid reaches 0 or 1 only at
  infinity, so exact targets would push the weights to grow forever.
- The training set is shuffled before every epoch, with the seed, so runs repeat.
  In label order the network would keep forgetting the digits it saw earlier.
- Progress is printed during each epoch; after each epoch the test accuracy is
  measured and written to the log.

The log (`<name>.log.json`) records the topology, resolution, learning rate, seed,
initialization and sample counts, and per epoch: training loss, test accuracy,
accuracy per class, duration and samples per second.

## Evaluation

`eval` prints the overall test accuracy, a **confusion matrix** (rows are true
classes, columns are predicted classes) and the accuracy per class. It shows not
only how often the network is wrong, but which classes it mixes up. How to read it
is in [Evaluation](../Theory/Evaluation.md).

## Reference results

5 epochs, learning rate 0.1, seed 42, `ScaledNormal`, Apple Silicon, Release build:

| Model | Weights | Time per epoch | Test accuracy |
| --- | --- | --- | --- |
| `mnist16-20-20-11` | 5,740 | 2.7 s | 94.83% |
| `mnist28-100-11` | 79,500 | ≈ 28 s | 97.02% |

Throughput is about 24,000 samples per second for the 16×16 model and about 2,400
for the 28×28 model.

## History

| Task | What changed |
| --- | --- |
| NN-4 | Trainer created: `download`, `train`, `eval`, training log, reference models |
| NN-6 | Document created |
