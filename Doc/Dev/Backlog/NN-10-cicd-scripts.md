# NN-10: CI/CD scripts

| Priority | Size | Depends on |
| --- | --- | --- |
| 2 | S | — |

## Goal

A `CICD/` folder in the repository root with scripts that build, test, check and run
the project the same way every time. The first version:

- `CICD/build.sh`: restore, build, test.
- `CICD/run-local.sh`: calls `build.sh`, then starts the viewer.

The exact structure is to be designed in this task.

## Why

- One command instead of several remembered ones.
- The guard scripts from NN-6 (`Doc/Dev/Guard/`) belong next to the build, so that
  closing a task is one command too.
- The same scripts can later run on a CI server.

## Scope

- Design the `CICD/` structure (scripts, shared settings, logs).
- `build.sh` and `run-local.sh`.
- Move the guard scripts from `Doc/Dev/Guard/` into the new structure.
- Decide what to do with the outdated `azure-pipelines.yml` (it targets a Windows
  2016 image and Visual Studio build tasks): update, replace or delete.
- Restart handling for the viewer: a rebuild changes the fingerprinted framework file
  names, and a running dev server must be restarted or the page hangs on "Loading".

## Out of scope

- Publishing the viewer to a hosting service.
- Release versioning.

## Open questions

- Bash only, or also PowerShell for Windows?
- A CI server (GitHub Actions, Azure Pipelines) now or later?
- Should `run-local.sh` watch for changes (`dotnet watch`) or rebuild on demand?

## Done when

- `CICD/run-local.sh` builds, tests and starts the viewer from a clean clone.
- The guard scripts run from `CICD/`.
- `azure-pipelines.yml` is updated, replaced or removed.

## Documentation

- `Doc/Dev/README.md` (update: how to build, run and close a task with the scripts)
