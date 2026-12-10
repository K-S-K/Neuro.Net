# NN-14: Training tool in Blazor

| Priority | Size | Depends on |
| --- | --- | --- |
| 4 | L | NN-8, NN-12 |

## Goal

A Blazor page to configure a network (layers, initialization, learning rate),
train it in the browser and watch training as it happens.

## Why

- See learning, not only its result: loss and accuracy curves per epoch, weight maps
  of hidden neurons forming from noise, neurons going into saturation.
- Try configurations quickly and compare them side by side.

## Scope

- Network configuration: input resolution, hidden layer sizes, weight initialization,
  learning rate, epochs, seed, biases.
- Training in the browser without freezing the page (chunks of samples per frame,
  or a web worker).
- Live charts: loss and accuracy per epoch, reusing the `TrainingLog` format of
  `NN.Trainer`.
- Live weight maps of selected neurons.
- Save the trained model as a file that the viewer can load.

## Out of scope

- Training on a server.
- Hyperparameter search.

## Open questions

- MNIST in the browser is about 50 MB uncompressed. Load a subset, or a compressed
  pre-packed file?
- Is WebAssembly fast enough to train the 28×28 model? The console trainer needs
  about 28 s per epoch natively.
- A separate page in the viewer, or a separate app?

## Done when

- A network can be configured, trained and saved from the browser.
- Charts and weight maps update during training.
- A model trained in the browser loads in the viewer.

## Documentation

- `Doc/Product/TrainingTool.md` (new)
- `Doc/Theory/WatchingTraining.md` (new: what the curves and weight maps tell us)
