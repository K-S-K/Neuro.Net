# NN-12: EMNIST letters as the "none" class

| Priority | Size | Depends on |
| --- | --- | --- |
| 3 | M | — |

## Goal

Train the "none" class on real handwritten letters from EMNIST in addition to the
generated blanks, noise and scribbles.

## Why

- Letters drawn in the viewer are recognised as confident digits today. The network
  has never seen a letter, so it can only choose between the digits it knows.
- This is a clear lesson about out-of-distribution input: a network can only say
  what its training data taught it to say.
- Test accuracy for "none" is optimistic today, because its test images come from
  the same generator as its training images. Real letters give an honest measure.

## Scope

- Download and verify EMNIST letters (pinned checksums, like MNIST).
- Mix letters into the "none" class for training and testing.
- Exclude letters that look like digits (for example `O`, `I`, `l`, `S`, `Z`, `B`),
  or decide how to handle them.
- EMNIST images are stored transposed relative to MNIST; handle the orientation.
- Retrain and compare with the current reference models, per class.

## Out of scope

- Recognising letters as their own classes.

## Open questions

- Which letters to exclude, and how to decide: by our judgement, or by measuring
  which letters the current model confuses with digits?
- How many letters per epoch, compared with the 6,000 generated "none" samples?

## Done when

- `NN.Trainer download` fetches EMNIST letters and verifies them.
- New reference models are trained; per-class results, including "none" on real
  letters, are recorded.
- Drawing letters in the viewer mostly gives "none".

## Documentation

- `Doc/Product/DataPipeline.md` (update: EMNIST)
- `Doc/Product/Trainer.md` (update: new download and training options)
- `Doc/Theory/OutOfDistribution.md` (update: results with real letters)
