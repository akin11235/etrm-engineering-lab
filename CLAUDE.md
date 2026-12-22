# Working in this repo

This is the product repo for ETRM Workshop. It currently holds documents only: no code, no lessons, no devcontainer. See [README.md](README.md).

Status and next steps live in [docs/04-decisions-and-risks.md](docs/04-decisions-and-risks.md) (decisions, open questions, risks). Keep status out of this file.

## Rules

- **Mark market claims as unchecked** (IESO rules, republication behaviour, time-zone handling, data terms) until verified against the operator's own documents.
- **Nothing about the name is verified.** Trademark and domain availability for "ETRM Workshop" have not been checked.
- **Lesson numbers come from the simulator's golden fixtures** (`../etrm-settlement/tests/golden/`), not from invented figures.
- **Vocabulary:** "Level" is a curriculum level (1 to 5). "Milestone" is a step in the product plan. Lesson steps are Understand, Engineer, Prove. Do not reuse "Stage" or "Phase": those belong to the roadmap in `../etrm-settlement`.
- Record a choice someone might undo in the decisions document, with the reason.

## Git

- Ask before committing. One commit when asked for one.
- There are no GitHub credentials in the agent environment. The owner creates the remote and pushes from their own terminal.
