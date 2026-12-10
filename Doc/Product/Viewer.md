# Viewer

A Blazor WebAssembly app: draw a digit with a trackpad or a mouse and watch every
layer of the network respond in real time. Project: `NN.Viewer`.

## Running

```bash
dotnet run --project NN.Viewer --launch-profile http
```

Then open <http://localhost:5125>. The first load takes a few seconds while the .NET
runtime downloads.

After every rebuild, **restart the dev server**. A rebuild gives the framework files
new fingerprinted names, the running server keeps serving the old list, and the page
hangs on "Loading". [NN-10](../Dev/Backlog/NN-10-cicd-scripts.md) will automate this.

## The page

### Toolbar

- **Model:** the reference models embedded in the app, plus a model loaded from a file
  with **Load file…**. Any model trained with [Trainer](Trainer.md) works if its input
  is square and at most 28×28.
- Topology (for example `256-20-20-11`) and the test accuracy stored in the model.

### Draw a digit

- A square canvas. Drawing works with click-and-drag or three-finger drag on a
  trackpad.
- **Clear** empties the canvas.
- **raw (no normalization)** skips the MNIST-style preparation and just shrinks the
  canvas to 28×28. Use it to see what distribution shift does: draw the same digit
  small in a corner with and without it.

### What the network sees

The actual input grid (16×16 or 28×28) after [preprocessing](DataPipeline.md),
and the time spent on preprocessing and on the forward pass. For the 16×16 model
both take about 2 ms.

### Answer

The winning label with its output value, and one bar per output neuron. An empty
canvas answers `Empty — "none"`.

### Neuron

Click a neuron in the network view to inspect it:

- `net input z = Σ w·a` → sigmoid → activation, with a "saturated" tag when the
  activation is below 0.01 or above 0.99;
- **pushes up** and **pushes down**: the sums of the positive and negative
  contributions; together they give `z`;
- for a first-layer neuron, two heatmaps over the input grid: the **weights** (what
  the neuron looks for) and **weight × current input** (the same map masked by the
  drawing; its sum is `z`);
- for deeper neurons, one column per neuron of the previous layer: a pale bar for
  the weight and a solid bar for its contribution.

Green means positive (pushes the neuron up), pink means negative (pushes it down).

### The network

The input grid on the left, then one column of neurons per layer.

- **Neurons** are grey by activation: white is 0, black is 1. Rings mark
  saturated neurons (orange), the winning output (green) and the selected neuron
  (blue).
- **Lines** show contributions: weight × activation of the source neuron. Green
  pushes the target up, pink pushes it down. Width and opacity grow with strength,
  measured relative to the strongest line in the same layer.
- **lines per neuron** (0–20, default 5): only the strongest incoming contributions of
  each neuron are drawn.
- **low / high** (a lookup table for lines): lines weaker than *low* are hidden, lines
  at or above *high* are drawn at full strength, and the range between is stretched.
  The two sliders cannot cross.
- **Hover a neuron** for a hint:

  ```text
  hidden layer 1, neuron 3
  net input z = Σ w·a = -12.60
  sigmoid → 0.000
  pushes: up +5.77, dn -3.65
  ```

- **Hover an input cell** for a hint with the strongest first-layer neurons it
  pushes right now:

  ```text
  input pixel x: 1, y: 13
  value 0.010
  up → neuron 0 +0.01
  dn → neuron 6 -0.00
  ```

- **Click a neuron** to fade all other lines and open it in the Neuron panel; click
  again to deselect.

The view fills the panel width and exactly the window height, so the whole network
is visible at once.

How to read all this is in [Reading a network](../Theory/ReadingANetwork.md).

## How it works

| File | Role |
| --- | --- |
| `Services/Recognizer.cs` | Everything between the drawing and the answer: normalize, preprocess, forward pass, winner, timings |
| `Services/LayerState.cs` | Per layer: weights (copied once per model), activations and net inputs (copied after every forward pass) |
| `Services/Contributions.cs` | Top-K contributions per neuron, push-up and push-down sums |
| `Services/ModelLibrary.cs` | Lists and loads the models embedded in the assembly |
| `Services/Svg.cs` | Culture-independent number formatting and colours for SVG |
| `wwwroot/js/drawing.js` | Pointer input; sends strokes to .NET at most once per animation frame |
| `wwwroot/js/layout.js` | Measures the space available to the network view |
| `Pages/Home.razor` | The page |
| `Components/*.razor` | `DrawingCanvas`, `InputGrid`, `OutputBars`, `NetworkView`, `GridHoverTargets`, `NeuronInspector`, `HeatMap` |

Design decisions:

- **Components only display.** All computation happens in `Recognizer` and the
  services, so the same logic could serve another front end.
- **Latest drawing wins.** While .NET processes one drawing, newer strokes replace any
  waiting ones instead of queueing, so the answer never lags behind the pen.
- **Models are embedded resources.** Every `models/*.model.json` is compiled into the
  app, so a newly trained reference model appears after a rebuild with no file list
  to update.
- **Numbers in SVG are culture-independent.** In a browser with a Russian or German
  locale, `0.5` would otherwise be written as `0,5` and break the SVG.
- **Hover targets are a separate component** that re-renders only when the grid size
  changes, so 784 invisible cells do not slow down drawing.
- **The view size is measured** by `layout.js`: the SVG's width follows the panel's
  proportions, and the height is the window height minus everything above and below
  the view in the panel.

## History

| Task | What changed |
| --- | --- |
| NN-4 | Viewer created: drawing, normalization, input grid, answer, network view with contribution lines, top-K and LUT sliders, hints, neuron inspector, fit-to-window layout |
| NN-6 | Document created |
