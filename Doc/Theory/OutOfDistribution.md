# Out-of-distribution input

## A classifier must choose

A network trained on the ten digits has ten outputs. Show it a letter, a scribble or
an empty canvas, and it still picks one of the ten, often with high confidence. It
has no way to say "this is not a digit", because nothing in training taught it that.

Input unlike anything in the training data is called **out-of-distribution**.

## Our approach: an 11th class, "none"

We added an output `none` from the beginning and trained it on generated images
(see [Data pipeline](../Product/DataPipeline.md)):

| Kind | Share | What the network learns |
| --- | --- | --- |
| Blank or a tiny mark | 20% | An empty canvas is not a digit |
| Pixel noise | 20% | Ink alone is not a digit |
| Scribbles, 3–6 strokes | 60% | Random lines are not a digit |

## Label noise: why scribbles have at least 3 strokes

One random stroke is often a perfect `1`; two can be a `7` or a `4`. Labelling such
images "none" would teach the network contradictions: the same shape is a digit in
MNIST and "none" in our data. Wrong or ambiguous labels are called **label noise**;
they make a network less sure of everything. So scribbles always have 3 to 6 strokes.

## The limits

- **"none" knows only what it was shown.** Letters were never in training, so a
  drawn `A` or `S` is often recognised as a confident digit.
  [NN-12](../Dev/Backlog/NN-12-emnist-none.md) adds real handwritten letters.
- **Test accuracy for "none" is optimistic.** Its test images come from the same
  generator as its training images, so the test measures how well the network learned
  our generator, not how well it rejects real non-digits.

## What to try in the viewer

- An empty canvas: the answer is "none".
- A tiny dot: thanks to capped upscaling it stays tiny, and the answer should be
  "none".
- A scribble: usually "none".
- A letter: often a confident digit. This is the open problem.

## History

| Task | What changed |
| --- | --- |
| NN-6 | Written from the NN-4 design of the "none" class |
