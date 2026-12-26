# ETRM Engineering Lab

Practical engineering training for developers building Energy Trading and Risk Management (ETRM) systems.

**Status: concept plus a first slice.** The product thinking is in `docs/`. The code is a C# reference system: the hourly settlement engine, which reproduces every golden fixture case, and a health route. The Application, Infrastructure and Api layers are otherwise empty, and there are no lessons.

**Understand the business. Engineer the solution. Prove it works.**

## The idea in one paragraph

Each lesson starts from a realistic business event (a market price is corrected after settlement; meter data arrives late; two traders use the same risk limit at once). The learner receives a working codebase and database in a known state, investigates the problem, changes the code, and then proves the result with automated tests that check business outcomes. It teaches how to engineer the systems behind energy trading, not how to operate a market.

## Documents

| File | What it is |
|---|---|
| [docs/01-product.md](docs/01-product.md) | Vision, problem, principles, lesson format, audience, positioning |
| [docs/02-curriculum.md](docs/02-curriculum.md) | The lessons by part, the core set, and the three pilot lessons |
| [docs/03-environment.md](docs/03-environment.md) | How a lesson environment is built, started, saved, reset and verified |
| [docs/04-decisions-and-risks.md](docs/04-decisions-and-risks.md) | Decisions made, open questions, and the risks |
| [docs/05-learner-experience.md](docs/05-learner-experience.md) | What a learner does in a lesson today (start, Simulator, change the code, the eleven checks), and the planned browser mode |
| [docs/06-tutorial-whats-in-the-lab.md](docs/06-tutorial-whats-in-the-lab.md) | A guided tour of the code and tests that exist today, with exercises |
| [lessons/008-late-meter-data/author/mockup.html](lessons/008-late-meter-data/author/mockup.html) | A clickable mockup of lesson 8. Open it in a browser. It is a picture of the target, not working software |
| [docs/reference-system/](docs/reference-system/) | Architecture, glossary, simulator relationship and decision records for the C# reference system |

## How this relates to the other repos

| Repo | Role |
|---|---|
| `etrm-engineering-lab` (this one) | The product: lessons, environment design, verification |
| `src/`, `tests/` (this repo) | The C# / ASP.NET Core reference system the lessons are built from. No dependency on the other repos |
| `../etrm-simulator` | A separate Python and React simulator for learning how the market works. Optional background reading. This repo does not depend on it: the fixtures it once produced are copied into `fixtures/golden/` and owned here |
| `../energytrade` | The earlier skeleton, now superseded and not developed. See [ADR 0004](docs/reference-system/adr/0004-reference-system-inside-the-lab.md) |

## Run it

You need the .NET 10 SDK (`dotnet --version` should print 10.0.x) and Docker.

```bash
docker compose up -d            # PostgreSQL on localhost:55432 (not used by the code yet)
dotnet build
dotnet test
dotnet run --project src/EngineeringLab.Api      # then open http://localhost:5254/health
```

Warnings are errors, nullable reference types are on, money is `decimal`, and the Domain project references nothing outside itself. The architecture is in [docs/reference-system/architecture.md](docs/reference-system/architecture.md).

## Try it as a student (author only)

Running this repo gives you the finished solution, where the lesson's bug is already fixed. To see what a learner sees, with the bug present and on its own database and ports:

```bash
python3 scripts/student-mode.py        # builds the lesson zip, unpacks it in /tmp/lab-student, opens http://localhost:5300/
python3 scripts/student-mode.py stop   # deletes that copy and its database
```

The student copy uses database port 55442 and app port 5300, so it never clashes with this repo (55432 and 5254).
