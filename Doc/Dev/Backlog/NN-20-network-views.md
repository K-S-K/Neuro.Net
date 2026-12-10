# NN-20: Alternative network views

| Priority | Size | Depends on |
| --- | --- | --- |
| 7 | M–L | — |

## Goal

More ways to look at a network in the viewer, especially at large layers:

- a simplified layer map;
- neighbouring neurons merged into groups that can be expanded;
- a 3D view with semi-transparent layer surfaces.

## Why

- The current view works well for 20-neuron layers, but a 100-neuron layer is already
  dense, and larger networks will not fit.
- Different views answer different questions: which neurons matter, how layers
  relate, where activity flows.

## Scope

- To be designed in the task. Candidates: grouping by similar weights rather than by
  position; a heatmap per layer; a 3D view with WebGL.

## Out of scope

- Editing a network in the view.

## Open questions

- Hidden neurons have no natural order (permutation symmetry), so "neighbouring"
  neurons are not related. Group by weight similarity instead?
- Which 3D approach: a JavaScript library or plain WebGL?

## Done when

- At least one alternative view is available in the viewer and useful for the
  28×28 model.

## Documentation

- `Doc/Product/Viewer.md` (update: new views)
