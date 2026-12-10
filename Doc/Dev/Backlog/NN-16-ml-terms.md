# NN-16: ML terms instead of biological names

| Priority | Size | Depends on |
| --- | --- | --- |
| 5 | S | — |

## Goal

Rename the old biologically named types and members to the terms used in machine
learning literature. New code already uses ML terms.

## Why

The code should speak the same language as books, papers and other people. That makes
it easier to read the code next to the theory, and to talk about it.

## Scope

Candidates (the final list is agreed in the task):

| Today | ML term |
| --- | --- |
| `NeuroItem` | neuron, unit |
| `nucleus` | neurons of a layer |
| `NeuroSignal` | input value |
| `INeuroTransmitter`, `SynapticKnobs` | outputs |
| `NeuroImpulse` | layer computed (event) |
| "dendrites" in comments | inputs |

## Out of scope

- Changing behaviour. This is a pure refactoring: all tests must pass unchanged,
  except for the names they use.

## Open questions

- Keep the event-chained layer design, or replace it with a plain loop over layers
  while renaming?

## Done when

- No biological names remain in public API, members or comments.
- All tests pass.

## Documentation

- `Doc/Product/Solver.md` (update: names)
