# Working in this repo

This is the product repo for ETRM Engineering Lab, and it also holds the C# reference system the lessons are built from (`src/`, `tests/`). No lessons and no Dev Container yet. See [README.md](README.md).

## Commands

```bash
dotnet build
dotnet test
docker compose up -d      # PostgreSQL, not used by the code yet
```

The golden fixtures in `fixtures/golden/` belong to this repo. They were first exported from the separate simulator and copied here (ADR 0005). Change an expected value only with a stated reason in the decisions document.

Status and next steps live in [docs/04-decisions-and-risks.md](docs/04-decisions-and-risks.md) (decisions, open questions, risks). Keep status out of this file.

## Rules

- **Mark market claims as unchecked** (IESO rules, republication behaviour, time-zone handling, data terms) until verified against the operator's own documents.
- **Nothing about the name is verified.** Trademark and domain availability for "ETRM Engineering Lab" have not been checked.
- **Lesson numbers come from the golden fixtures in this repo** (`fixtures/golden/`), or from a case run in this repo's own tests, never from invented figures. A figure worked by hand is labelled as such.
- **Vocabulary:** "Level" is a curriculum level (1 to 5). "Milestone" is a step in the product plan. Lesson steps are Understand, Engineer, Prove. Do not mix in other words for these (for example "Stage" or "Phase"), so each term means one thing.
- Keep the Domain project free of framework and I/O references. Money is `decimal`. The reference system is built in slices a lesson needs, starting with pilot 1.
- Record a choice someone might undo in the decisions document, with the reason.

## Git

- Ask before committing. One commit when asked for one.
- There are no GitHub credentials in the agent environment. The owner creates the remote and pushes from their own terminal.
