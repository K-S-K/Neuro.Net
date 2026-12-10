# Evaluation

## Train and test sets

A network is trained on one set of examples and measured on another set it has
never seen. Measuring on the training set would only show how well it memorized.
MNIST has 60,000 training and 10,000 test images; we add 6,000 and 1,000 generated
"none" images.

## Accuracy

The share of test images where the strongest output is the correct class:

| Model | Weights | Test accuracy |
| --- | --- | --- |
| `mnist16-20-20-11` | 5,740 | 94.83% |
| `mnist28-100-11` | 79,500 | 97.02% |

14 times more weights and the full 28×28 resolution give about 2 percentage points.
That is about 40% fewer errors (2.98% against 5.17%).

## Confusion matrix

One number hides **where** the network fails. A confusion matrix has a row for each
true class and a column for each predicted class; each cell counts test images.
The diagonal holds the correct answers, everything else is a mistake.
This is `mnist16-20-20-11` (a dot means zero):

```text
           0     1     2     3     4     5     6     7     8     9  none
     0   967     .     2     2     .     2     2     1     2     .     2
     1     .  1118     3     2     .     1     2     .     2     .     7
     2     7     .   976     4    10     1     5    12     7     1     9
     3     2     .    21   940     1    15     4     6    17     3     1
     4     1     .     6     .   922     .     9     1     3    39     1
     5     8     3     1    22     3   809    14     3    16     5     8
     6    17     4     6     1     6     6   911     .     6     .     1
     7     4     8    24     2     2     .     1   966     .    14     7
     8     3     1     7    13     9     9     4     3   918     4     3
     9     6     6     1    18    18     6     .     9     7   936     2
  none     3     .     6     5     9     1     4     .     1     3   968

Per-class accuracy:  0 98.7%  1 98.5%  2 94.6%  3 93.1%  4 93.9%  5 90.7%
                     6 95.1%  7 94.0%  8 94.3%  9 92.8%  none 96.8%
```

What it tells us:

- **The biggest single mistake is 4 → 9** (39 images): a 4 with a closed top looks
  like a 9. Next come 7 → 2 (24), 5 → 3 (22) and 3 → 2 (21): pairs that share most
  of their strokes.
- **5 is the hardest digit** (90.7%), **0 and 1 are the easiest** (98.7%, 98.5%).
- **Mistakes are not symmetric:** 39 fours were taken for nines, but only 18 nines for
  fours.
- **"none" rarely steals digits:** the `none` column is small, so the network does not
  reject real digits often. But remember that its "none" test is optimistic (see below).

`NN.Trainer eval` prints this for any model (see [Trainer](../Product/Trainer.md)).

## Loss and accuracy per epoch

The training log records the training loss and the test accuracy after every epoch.
Loss going down while test accuracy stops improving or drops is a sign of
**overfitting**: the network starts memorizing the training set. Our reference models
train for 5 epochs, and test accuracy is still rising at the end:

| Epoch | `mnist16-20-20-11` | `mnist28-100-11` |
| --- | --- | --- |
| 1 | 91.13% | 94.31% |
| 2 | 92.78% | 95.68% |
| 3 | 93.97% | 96.25% |
| 4 | 94.57% | 96.47% |
| 5 | 94.83% | 97.02% |

The gains shrink with every epoch, but they have not stopped: more epochs would
probably help a little.

## An honest test

A test is only as good as its data. Our "none" test images come from the same
generator as the training ones, so "none" accuracy is optimistic
(see [Out-of-distribution input](OutOfDistribution.md)).

## History

| Task | What changed |
| --- | --- |
| NN-6 | Written from the NN-4 evaluation work |
