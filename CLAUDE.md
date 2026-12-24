# Working in this repo

This is the product repo for ETRM Engineering Lab, and it also holds the C# reference system the lessons are built from (`src/`, `tests/`). No lessons and no Dev Container yet. See [README.md](README.md).

The lab is an independent product. `../etrm-simulator` is a separate Python and React project that teaches how the market works. Do not edit it from here, and do not read from it at build or run time (ADR 0005).

Status and next steps live in [docs/04-decisions-and-risks.md](docs/04-decisions-and-risks.md) (decisions, open questions, risks). Keep status out of this file.

## Commands

```bash
dotnet build
dotnet test                                              # the Infrastructure tests need Docker running
dotnet test --filter "FullyQualifiedName~Real_day"     # one group of tests, by name
dotnet run --project src/EngineeringLab.Api            # then open http://localhost:5254/health
docker compose up -d --wait                             # local PostgreSQL (stop it with docker compose down)
dotnet tool restore                                    # pins dotnet-ef to the version in dotnet-tools.json
dotnet ef database update --project src/EngineeringLab.Infrastructure   # apply migrations to the local database
dotnet ef migrations add <Name> --project src/EngineeringLab.Infrastructure --output-dir Persistence/Migrations
```

CI (`.github/workflows/ci.yml`) restores, builds in Release and tests. It is green on GitHub (private repo `akin11235/etrm-engineering-lab`). The `gh` tool is not installed in the agent environment, so ask the owner to look at the Actions tab.

## Where things are

| What | Where |
|---|---|
| Domain rules, no framework or I/O | `src/EngineeringLab.Domain/` (settlement in `Settlement/`) |
| Use cases and ports | `src/EngineeringLab.Application/` |
| EF Core, adapters | `src/EngineeringLab.Infrastructure/` |
| REST endpoints | `src/EngineeringLab.Api/` |
| Fixture tests | `tests/EngineeringLab.Domain.Tests/` (`Golden.cs` reads and maps the fixtures; `SettlementGoldenTests.cs` runs every case) |
| Golden fixtures, owned here | `fixtures/golden/` (see its README) |
| Product, curriculum, environment design | `docs/01-product.md`, `02-curriculum.md`, `03-environment.md` |
| One folder per lesson. `author/` holds the card, mockup, build plan and solution, and is never exported to learners. Lesson 8's step status is in `author/build-plan.md` | `lessons/<number>-<name>/` |
| A guided tour of the code and tests, with exercises | `docs/06-tutorial-whats-in-the-lab.md` |
| What a learner sees, and a clickable mockup | `docs/05-learner-experience.md`, `lessons/008-late-meter-data/author/mockup.html` |
| Architecture and decision records | `docs/reference-system/` (ADRs 0001 to 0005) |

## Rules

- **Mark market claims as unchecked** (IESO rules, republication behaviour, time-zone handling, data terms) until verified against the operator's own documents.
- **Nothing about the name is verified.** Trademark and domain availability for "ETRM Engineering Lab" have not been checked.
- **Lesson numbers come from the golden fixtures in this repo** (`fixtures/golden/`), or from a case run in this repo's own tests, never from invented figures. A figure worked by hand is labelled as such.
- **Golden fixtures belong to this repo.** They were first exported from the separate simulator and copied here. Change an expected value only with a stated reason in the decisions document.
- **Vocabulary:** "Level" is a curriculum level (1 to 5). "Milestone" is a step in the product plan. Lesson steps are Understand, Engineer, Prove. Do not mix in other words for these (for example "Stage" or "Phase"), so each term means one thing.
- Keep the Domain project free of framework and I/O references. Money is `decimal`, rounded half away from zero to four places. Warnings are errors. The reference system is built in slices a lesson needs, starting with pilot 1.
- **Parsing stays out of the Domain project.** Fixture JSON is read and mapped in the test project.
- The mockup is a picture of the target, not working software. Do not claim a UI works unless it was seen in a browser.
- Record a choice someone might undo in the decisions document, with the reason.

## Working with the owner

- Check numbers by running them before writing them into a document or lesson.
- Propose and get a yes before building something the owner will see or use, such as a UI or a lesson.
- Write plainly. Keep the same word for the same thing across the docs.

## Git

- Ask before committing. One commit when asked for one, staging files by name.
- There are no GitHub credentials in the agent environment. The owner creates the remote and pushes from their own terminal.
