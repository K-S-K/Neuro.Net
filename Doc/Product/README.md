# Product

What Neuro.Net is made of and how each part works. Each document describes the
current state of one part and ends with the history of tasks that changed it.

| Document | Part | Projects |
| --- | --- | --- |
| [Solver](Solver.md) | The network: layers, forward pass, training, weight initialization, layer inspection | `NN.Solver`, `NN.Matrix` |
| [Model format](ModelFormat.md) | How a trained network is saved and loaded | `NN.Model` |
| [Data pipeline](DataPipeline.md) | From MNIST files and live drawings to network inputs | `NN.Data` |
| [Trainer](Trainer.md) | Console app: download data, train, evaluate | `NN.Trainer` |
| [Viewer](Viewer.md) | Browser app: draw a digit and watch the network think | `NN.Viewer` |

## How the parts fit together

![Training path and live path through the data pipeline](img/data-pipeline.svg)

- **Training:** MNIST images and generated "none" images go through the
  `Preprocessor` into `NN.Trainer`, which trains a network and saves it as a model file.
- **Live:** in the viewer, a drawing is first prepared the way MNIST digits were
  (`CanvasNormalizer`), then goes through the same `Preprocessor` with the settings
  stored in the model file. So the network sees live input prepared exactly like
  its training data.
