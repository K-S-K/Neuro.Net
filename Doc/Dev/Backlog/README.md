# Backlog

Tasks we plan to do, one file per task. A task leaves this folder when it is done:
its file is deleted, and what it built is described in [Product](../../Product/README.md)
and, where it taught us something, in [Theory](../../Theory/README.md).
The whole flow is described in [Development flow](../README.md).

## Priorities

| Priority | Task | Size | Depends on |
| --- | --- | --- | --- |
| 1 | [NN-8: Bias in layers](NN-8-bias.md) | S | — |
| 2 | [NN-10: CI/CD scripts](NN-10-cicd-scripts.md) | S | — |
| 3 | [NN-12: EMNIST letters as the "none" class](NN-12-emnist-none.md) | M | — |
| 4 | [NN-14: Training tool in Blazor](NN-14-training-tool.md) | L | NN-8, NN-12 |
| 5 | [NN-16: ML terms instead of biological names](NN-16-ml-terms.md) | S | — |
| 6 | [NN-18: Binary model format](NN-18-binary-model-format.md) | S | — |
| 7 | [NN-20: Alternative network views](NN-20-network-views.md) | M–L | — |

Sizes: **S** is a few sessions, **M** is about a week of evenings, **L** is several weeks.

## Current plan

In progress: **NN-6: Development flow normalization** (this backlog, the documentation
folders, the guard scripts and the documentation of NN-4).

Next, in this order:

1. **NN-8: Bias.** The smallest step with the biggest effect on understanding: a neuron
   no longer has to pass through zero. The model format already has a `biases` field.
   The viewer can show it right in the neuron hint: `z = Σ w·a + b`.
2. **NN-10: CI/CD scripts.** Small, and it gives one command to build, test and check
   the documentation before closing a task.
3. **NN-12: EMNIST letters.** Letters drawn in the viewer are recognised as confident
   digits today. Real handwritten letters as "none" fix exactly that, and show how
   training data defines what a network can say.
4. **NN-14: Training tool.** It becomes much more interesting once the network has
   biases and a "none" class trained on letters.

The binary format (NN-18) can wait: the largest model is 3.0 MB of JSON and loads fast.
The rename (NN-16) is a pure refactoring and fits between larger tasks.

## Task numbers

Tasks have even numbers (NN-4, NN-6, NN-8, …), merge requests have odd numbers.
A task's branch starts with its number, for example `NN-8-Bias`.

## Task template

Every task file is named `NN-<number>-<slug>.md` and has these sections
(the guard checks them):

```markdown
# NN-8: Bias in layers

| Priority | Size | Depends on |
| --- | --- | --- |
| 1 | S | — |

## Goal

## Why

What we want to learn or understand by doing it.

## Scope

## Out of scope

## Open questions

## Done when

## Documentation

- `Doc/Product/Solver.md` (update)
- `Doc/Theory/Bias.md` (new)
```

The **Documentation** section is the contract for closing the task: every file listed
there must exist when the task is closed and must have a row for the task in its
history table (`| NN-8 | What changed |`). We agree on this list together with the
rest of the approach, before the work starts.
