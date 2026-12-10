# Data pipeline

From MNIST files and live drawings to network inputs. Project: `NN.Data`.

![Training path and live path through the data pipeline](img/data-pipeline.svg)

## Classes

The network learns 11 classes: digits `0`–`9` and `none` (not a digit).
`DigitClasses` holds the image size (28), the class count and the label names.

| Class | Role |
| --- | --- |
| `DigitDataset` | Loads the MNIST train and test sets, adds generated "none" images |
| `IdxReader` | Reads the IDX file format of MNIST |
| `NoneGenerator` | Generates "none" images: blank, noise, scribbles |
| `StrokeRasterizer` | Draws strokes as anti-aliased pixels |
| `CanvasNormalizer` | Prepares a live drawing the way MNIST digits were prepared |
| `Downsampler` | Area-averaging from 28×28 to a smaller grid |
| `Preprocessor` | Turns 28×28 bytes into network inputs |

## MNIST

- 60,000 training and 10,000 test images of 28×28 bytes, from the torchvision mirror
  `https://ossci-datasets.s3.amazonaws.com/mnist/`.
- `NN.Trainer download` saves them to `data/mnist/` and checks each file against a
  pinned SHA-256 checksum (cross-checked with the MD5 sums published by torchvision).
  The data is not committed.
- Images are kept in memory as raw bytes (`LabeledImage`) and preprocessed on the fly,
  per sample. This keeps memory small, and preprocessing is fast enough not to matter.

## The "none" class

`NoneGenerator` creates 6,000 training and 1,000 test images with fixed seeds, so the
data is the same on every run:

| Kind | Share | Purpose |
| --- | --- | --- |
| Blank or a tiny mark | 20% | An empty canvas must answer "none" |
| Pixel noise | 20% | Ink alone is not a digit |
| Scribbles, 3–6 strokes | 60% | Closest to a real non-digit drawing |

Scribbles never have fewer than 3 strokes: one or two random strokes often look like
a real digit (a line is a `1`), and labelling them "none" would be label noise.
Why "none" exists and what it cannot do is in
[Out-of-distribution input](../Theory/OutOfDistribution.md).

## Preprocessing

```text
28×28 bytes ──► ink 0..1 ──► area-average to 16×16 (16×16 models only) ──► scale to 0.01..1.0 ──► network
```

- **Area averaging** weights every source pixel by how much of it falls into a target
  cell, so thin strokes are never lost.
- **Inputs start at 0.01, not 0.** The weight update is `Δw = lr · δ · input`, so a zero
  input would never train its weights.
- The resolution and the value range are stored in the model file, so the viewer
  uses exactly the settings the model was trained with.

Why inputs are scaled and what happens when live input differs from training data is
in [Input normalization](../Theory/InputNormalization.md).

## Live drawings

A drawing arrives as strokes: lists of points in canvas units, `(0,0)` top-left,
`(1,1)` bottom-right. `CanvasNormalizer` repeats the MNIST preparation:

1. Find the bounding box of all points.
2. Scale so that the longer side becomes 20 px, keeping the aspect ratio.
3. Draw the strokes centred by the bounding box, measure the **centre of mass** of
   the ink, and draw again shifted so the centre of mass lands at (14, 14).

Two deliberate differences:

- **The pen is fixed in 28×28 space** (radius 1.2 px, so strokes are about 2–3 px wide
  like in MNIST). A small drawing that is scaled up does not get fat strokes.
- **Upscaling is capped.** A drawing smaller than 25% of the canvas
  (`MinBoxFraction`) is not blown up to full size. A tiny accidental mark stays tiny,
  like the "tiny mark" samples the network learned as "none".

**Raw mode** skips all of this and just shrinks the whole canvas to 28×28. It exists
to see what happens without normalization.

`StrokeRasterizer` draws each stroke as segments with anti-aliasing: a pixel's ink is
`clamp(penRadius + 0.5 − d, 0, 1)`, where `d` is the distance from the pixel centre
to the nearest segment. Overlapping strokes take the maximum, not the sum.

## History

| Task | What changed |
| --- | --- |
| NN-4 | MNIST download and reading, "none" generator, preprocessing, stroke rasterizer, canvas normalizer |
| NN-6 | Document created |
