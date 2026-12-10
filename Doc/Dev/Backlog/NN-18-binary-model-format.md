# NN-18: Binary model format

| Priority | Size | Depends on |
| --- | --- | --- |
| 6 | S | — |

## Goal

A compact binary model file next to the JSON one, with the same content and the same
validation.

## Why

- The 28×28 reference model is 3.0 MB of JSON; as binary doubles it would be about
  0.6 MB, and loading it would not need text parsing.
- A chance to learn how binary formats are designed: header, version, endianness,
  checksums.

## Scope

- Binary writer and reader in `NN.Model`, sharing `ModelValidator`.
- Format detection by content (a magic header), not only by file extension.
- `NN.Trainer`: choose the output format.
- Viewer: load both formats.

## Out of scope

- Replacing JSON. JSON stays: it is readable and easy to compare in Git.
- Compression and quantization (float16, int8).

## Open questions

- Store metadata (labels, training info) as embedded JSON, or as binary fields?
- Doubles or floats for weights?

## Done when

- A model saved as binary and loaded back gives exactly the same weights as JSON.
- The viewer and the trainer read both formats.

## Documentation

- `Doc/Product/ModelFormat.md` (update: binary format)
