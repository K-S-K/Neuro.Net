# Input normalization

## A network learns its training data, not the task

A network does not learn "what a 3 is". It learns what the **training images** of a
3 look like: their size, position, stroke width and brightness. Input that differs in
any of these ways can confuse it, even if a human sees the same digit.

When the data at use time differs from the training data, it is called
**distribution shift**. The fix is to prepare input at use time **exactly** the way
the training data was prepared.

## How MNIST digits were prepared

The authors of MNIST normalized every scanned digit:

1. scale it so its longer side fits a 20×20 box, keeping the aspect ratio;
2. anti-alias it, so edges are grey, not jagged;
3. place it in a 28×28 image so that its **centre of mass** is in the centre.

So every MNIST digit has about the same size and position. A network trained on them
has never seen a small digit in a corner.

## What we do with a live drawing

The viewer's `CanvasNormalizer` repeats these steps for every drawing
(see [Data pipeline](../Product/DataPipeline.md)). Two details matter:

- **Fixed pen width** in 28×28 space: MNIST strokes are 2–3 px wide. If we scaled a
  small drawing up together with its pen, the strokes would come out fat, unlike
  anything in training.
- **Capped upscaling** for tiny drawings: a tiny accidental mark should stay tiny, not
  become a big bold shape that the network takes for a digit.

## The experiment: raw mode

Draw a digit small, in a corner of the canvas, and toggle **raw (no normalization)**:

- normalized, the network sees a centred, standard-size digit and answers correctly;
- raw, it sees a small shape off-centre, the kind of input it never saw, and the
  answer often becomes wrong or uncertain.

Same drawing, same network, different preparation. That is distribution shift.

## Scaling input values

Pixel values are scaled to **0.01..1.0**, not 0..1. A weight update is
`Δw = learningRate · δ · input`; with an input of exactly 0, the weights of background
pixels would never change. The small floor keeps every weight trainable.

The value range and the resolution are stored in the model file, so the viewer
always uses the settings the model was trained with.

## Downsampling

The 16×16 models get MNIST images reduced from 28×28 by **area averaging**: each
target cell takes the average of the source pixels it covers, weighted by how much of
each pixel falls inside. Simply picking every other pixel would lose thin strokes.

## History

| Task | What changed |
| --- | --- |
| NN-6 | Written from the NN-4 discussions and the raw-mode experiment |
