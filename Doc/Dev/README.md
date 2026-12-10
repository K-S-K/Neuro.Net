# Development flow

How work on Neuro.Net is planned, done and closed.

## Folders

| Folder | Content |
| --- | --- |
| [Backlog](Backlog/README.md) | Planned tasks, one file per task, with priorities and the current plan |
| [Guard](Guard/) | Scripts that check the documentation and the closing of a task |
| [Product](../Product/README.md) | What is built and how it works, one document per part of the product |
| [Theory](../Theory/README.md) | What we learned about neural networks, written to learn from |

## Rules

- **English only.** The repository is public, so code, comments and documents are in
  English. The guard rejects Cyrillic text in any file of the repository.
- **Task numbers are even** (NN-4, NN-6, NN-8, …); merge requests have odd numbers.
  A task's branch starts with its number.
- **Markdown** follows markdownlint: blank lines around headings, lists and code
  fences, and a language on every code fence (`text` for plain text and diagrams).
- **Product documents describe parts of the product, not tasks.** One part is changed
  by many tasks, and its document always describes its current state. Each document
  ends with a history table that lists the tasks that changed it.
- **Theory documents** collect what we discussed and measured: the idea, why it
  matters, how it shows up in this project, and our own numbers where we have them.

## Life of a task

1. **Plan.** Discuss the approach. Write or update the task file in the backlog,
   including the **Documentation** section: the Product and Theory documents the task
   will create or update.
2. **Work** on a branch named after the task, for example `NN-8-Bias`.
3. **Document.** Update the documents listed in the task. Add a row for the task to
   the history table of each of them.
4. **Close.** Delete the task file and its row in the backlog README. Documents that
   linked to the task file now have broken links: point them to the Product or Theory
   document that describes the result. Then run:

   ```bash
   Doc/Dev/Guard/check-closed.sh NN-8
   ```

5. **Commit and merge.**

## Guard scripts

Both scripts are run from anywhere inside the repository and exit with a non-zero
code when a check fails.

| Script | Checks |
| --- | --- |
| `check-docs.sh` | Backlog files and the backlog README table match; task numbers are even and unique; every task has the required sections; relative links in documents resolve; no Cyrillic text in the repository; markdownlint, if it is installed |
| `check-closed.sh NN-x` | Everything in `check-docs.sh`; the task is gone from the backlog; every document listed in the task's Documentation section exists and has a row for the task in its history table; `dotnet build` with 0 errors and `dotnet test` pass |

`check-closed.sh` reads the task's Documentation section from the last committed
version of the task file, so it still works after the file is deleted. A task that
never had a backlog file (like NN-6) must have a history row in at least one document
under `Doc/`. Use `--no-build` to skip the build and tests while iterating on
documents.

The scripts live here until NN-10 moves them into `CICD/`.

## History

| Task | What changed |
| --- | --- |
| NN-6 | Development flow, backlog, documentation folders and guard scripts introduced |
